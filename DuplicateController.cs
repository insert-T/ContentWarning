using ContentWarning;
using Photon.Pun;
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace Insightware
{
    /// <summary>
    /// Универсальный raycast-инструмент. Изначально умел только дублировать
    /// предметы под курсором, теперь поддерживает несколько режимов работы,
    /// переключаемых через MainController.RaycastToolWindow.
    /// </summary>
    public class DuplicateController : MonoBehaviour
    {
        public enum RayToolMode
        {
            Duplicate = 0,
            Delete = 1,
            Teleport = 2,
            Kill = 3,
            Inspect = 4,
            Freeze = 5,
            Spawn = 6,
            Grab = 7
        }

        private static MainController mainController;
        private static bool initialized = false;
        private static bool isEnabled = false;
        private static GameObject currentTarget = null;
        private static float duplicateDistance = 10f;
        private static Material highlightMaterial;
        private static Dictionary<GameObject, Material> originalMaterials = new Dictionary<GameObject, Material>();
        private static GameObject highlightObject = null;
        private static float checkInterval = 0.05f;
        private static float timer = 0f;
        private static CursorLockMode savedLockState = CursorLockMode.Locked;
        private static bool savedCursorVisible = false;
        private static bool debugLogging = true;

        // Кешированная камера
        private static Camera cachedCamera = null;
        private static float cameraCheckTimer = 0f;

        // Точка попадания луча — нужна для Teleport/Spawn, которым не важен
        // конкретный объект-цель, а важна точка в пространстве.
        private static Vector3 lastHitPoint;
        private static bool lastHitValid = false;

        // ---- Режим ----
        private static RayToolMode mode = RayToolMode.Duplicate;
        public static RayToolMode Mode
        {
            get { return mode; }
            set
            {
                if (mode != value)
                {
                    mode = value;
                    ClearHighlight();
                    currentTarget = null;
                    ReleaseGrab();
                    HideIndicator();
                }
            }
        }

        // Имя предмета для спавна в режиме Spawn (задаётся из меню)
        public static string SpawnItemName = "Apple";

        // Последний результат инспекции — читается из меню для отображения
        public static List<string> LastInspectLines = new List<string>();

        // ---- Freeze ----
        private class FrozenState
        {
            public bool wasKinematic;
            public RigidbodyConstraints constraints;
        }
        private static Dictionary<GameObject, FrozenState> frozenObjects = new Dictionary<GameObject, FrozenState>();
        private static HashSet<Player> frozenMonsters = new HashSet<Player>();

        // ---- Grab ----
        private static GameObject grabbedObject;
        private static Rigidbody grabbedRigidbody;
        private static bool grabbedUsedGravity;
        private static float grabDistance = 2.5f;
        private static Transform grabbedTransform;
        private static Vector3 grabOffset;
        private static bool isGrabbingCharacter = false;

        // ---- INDICATOR ----
        private static GameObject indicatorCube = null;
        private static Material indicatorMaterial = null;
        private static GameObject fixedTarget = null; // Зафиксированная цель для квадратика
        private static Vector3 fixedPoint; // Зафиксированная точка

        public static bool IsEnabled
        {
            get { return isEnabled; }
            set
            {
                isEnabled = value;

                if (isEnabled)
                {
                    savedLockState = Cursor.lockState;
                    savedCursorVisible = Cursor.visible;

                    Cursor.lockState = CursorLockMode.None;
                    Cursor.visible = true;

                    CreateIndicator();
                }
                else
                {
                    ClearHighlight();
                    ReleaseGrab();
                    HideIndicator();
                    DestroyIndicator();
                    fixedTarget = null;

                    Cursor.lockState = savedLockState;
                    Cursor.visible = savedCursorVisible;
                }

                MainController.logger.LogInfo($"🎯 Raycast Tool: {(isEnabled ? "ON" : "OFF")}");
            }
        }

        public static float GetDistance()
        {
            return duplicateDistance;
        }

        public static void SetDistance(float value)
        {
            duplicateDistance = Mathf.Clamp(value, 1f, 50f);
        }

        // Получение кешированной камеры
        private static Camera GetCamera()
        {
            if (cachedCamera == null || !cachedCamera.gameObject.activeInHierarchy)
            {
                cachedCamera = Camera.main;
                if (cachedCamera == null)
                {
                    Camera[] cameras = UnityEngine.Object.FindObjectsOfType<Camera>();
                    foreach (Camera cam in cameras)
                    {
                        if (cam.CompareTag("MainCamera"))
                        {
                            cachedCamera = cam;
                            break;
                        }
                    }
                }
            }
            return cachedCamera;
        }

        public static void Initialize(MainController controller)
        {
            mainController = controller;
            initialized = true;

            CreateHighlightMaterial();
            cachedCamera = Camera.main;

            MainController.logger.LogInfo("🎯 DuplicateController (Raycast Tool) инициализирован");
        }

        private static void CreateHighlightMaterial()
        {
            try
            {
                Shader shader = Shader.Find("Sprites/Default");
                if (shader == null) shader = Shader.Find("Legacy Shaders/Transparent/Diffuse");
                if (shader == null) shader = Shader.Find("Standard");
                if (shader == null) shader = Shader.Find("Unlit/Color");

                if (shader == null)
                {
                    MainController.logger.LogError("Не удалось найти ни один подходящий шейдер для подсветки!");
                    return;
                }

                highlightMaterial = new Material(shader);
                highlightMaterial.renderQueue = 3000;

                if (shader.name == "Standard")
                {
                    highlightMaterial.SetFloat("_Mode", 2);
                    highlightMaterial.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                    highlightMaterial.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                    highlightMaterial.SetInt("_ZWrite", 0);
                    highlightMaterial.DisableKeyword("_ALPHATEST_ON");
                    highlightMaterial.EnableKeyword("_ALPHABLEND_ON");
                    highlightMaterial.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                }

                MainController.logger.LogInfo($"🎯 Материал подсветки создан на шейдере: {shader.name}");
            }
            catch (Exception ex)
            {
                MainController.logger.LogError($"Ошибка создания материала: {ex.Message}");
            }
        }

        private static Color GetHighlightColorForMode(RayToolMode m)
        {
            switch (m)
            {
                case RayToolMode.Duplicate: return new Color(0f, 1f, 0f, 0.35f);
                case RayToolMode.Delete: return new Color(1f, 0f, 0f, 0.35f);
                case RayToolMode.Kill: return new Color(1f, 0f, 0f, 0.45f);
                case RayToolMode.Freeze: return new Color(0.3f, 0.9f, 1f, 0.35f);
                case RayToolMode.Inspect: return new Color(1f, 1f, 1f, 0.3f);
                case RayToolMode.Grab: return new Color(1f, 0f, 1f, 0.35f);
                case RayToolMode.Teleport: return new Color(1f, 1f, 0f, 0.4f);
                case RayToolMode.Spawn: return new Color(1f, 0.5f, 0f, 0.4f);
                default: return new Color(0f, 1f, 0f, 0.35f);
            }
        }

        // ==================== INDICATOR ====================

        private static void CreateIndicator()
        {
            if (indicatorCube != null) return;

            try
            {
                indicatorCube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                indicatorCube.name = "RaycastIndicator";

                UnityEngine.Object.Destroy(indicatorCube.GetComponent<Collider>());

                Shader shader = Shader.Find("Sprites/Default");
                if (shader == null) shader = Shader.Find("Legacy Shaders/Transparent/Diffuse");
                if (shader == null) shader = Shader.Find("Standard");

                indicatorMaterial = new Material(shader);
                indicatorMaterial.color = new Color(1f, 0f, 0f, 0.7f);

                if (shader != null && shader.name == "Standard")
                {
                    indicatorMaterial.SetFloat("_Mode", 2);
                    indicatorMaterial.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                    indicatorMaterial.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                    indicatorMaterial.SetInt("_ZWrite", 0);
                    indicatorMaterial.DisableKeyword("_ALPHATEST_ON");
                    indicatorMaterial.EnableKeyword("_ALPHABLEND_ON");
                    indicatorMaterial.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                }

                Renderer renderer = indicatorCube.GetComponent<Renderer>();
                if (renderer != null)
                {
                    renderer.material = indicatorMaterial;
                    renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    renderer.receiveShadows = false;
                }

                indicatorCube.SetActive(false);

                MainController.logger.LogInfo("🎯 Индикатор создан");
            }
            catch (Exception ex)
            {
                MainController.logger.LogError($"❌ Ошибка создания индикатора: {ex.Message}");
            }
        }

        private static void UpdateIndicator(Vector3 position, float size = 0.12f)
        {
            if (indicatorCube == null)
            {
                CreateIndicator();
                if (indicatorCube == null) return;
            }

            indicatorCube.transform.position = position;
            indicatorCube.transform.localScale = Vector3.one * size;
            indicatorCube.SetActive(true);

            if (indicatorMaterial != null)
            {
                Color color = GetHighlightColorForMode(mode);
                color.a = 0.7f;
                indicatorMaterial.color = color;
            }
        }

        private static void UpdateIndicatorOnTarget(GameObject target)
        {
            if (target == null)
            {
                HideIndicator();
                return;
            }

            try
            {
                // Получаем центр объекта
                Renderer renderer = target.GetComponentInChildren<Renderer>();
                Vector3 center;

                if (renderer != null)
                {
                    center = renderer.bounds.center;
                }
                else
                {
                    center = target.transform.position + Vector3.up * 0.5f;
                }

                UpdateIndicator(center, 0.15f);
            }
            catch
            {
                UpdateIndicator(target.transform.position + Vector3.up * 0.5f, 0.15f);
            }
        }

        private static void HideIndicator()
        {
            if (indicatorCube != null)
            {
                indicatorCube.SetActive(false);
            }
            fixedTarget = null;
        }

        private static void DestroyIndicator()
        {
            if (indicatorCube != null)
            {
                UnityEngine.Object.Destroy(indicatorCube);
                indicatorCube = null;
            }
            if (indicatorMaterial != null)
            {
                UnityEngine.Object.Destroy(indicatorMaterial);
                indicatorMaterial = null;
            }
        }

        public static void Update()
        {
            if (!initialized || !isEnabled) return;

            try
            {
                if (Cursor.lockState != CursorLockMode.None) Cursor.lockState = CursorLockMode.None;
                if (!Cursor.visible) Cursor.visible = true;

                timer += Time.deltaTime;
                if (timer >= checkInterval)
                {
                    timer = 0f;
                    UpdateTarget();
                }

                if (mode == RayToolMode.Grab)
                {
                    HandleGrabInput();
                }
                else if (Input.GetMouseButtonDown(0))
                {
                    HandleClick();
                }

                // Если есть зафиксированная цель - обновляем позицию индикатора
                if (fixedTarget != null && fixedTarget.activeInHierarchy)
                {
                    UpdateIndicatorOnTarget(fixedTarget);
                }
            }
            catch (Exception ex)
            {
                MainController.logger.LogError($"DuplicateController Update error: {ex.Message}");
            }
        }

        private static void HandleClick()
        {
            switch (mode)
            {
                case RayToolMode.Duplicate:
                    if (currentTarget != null) DuplicateItem(currentTarget);
                    break;
                case RayToolMode.Delete:
                    if (currentTarget != null) DeleteItem(currentTarget);
                    break;
                case RayToolMode.Kill:
                    if (currentTarget != null) KillTarget(currentTarget);
                    break;
                case RayToolMode.Freeze:
                    if (currentTarget != null) ToggleFreeze(currentTarget);
                    break;
                case RayToolMode.Inspect:
                    if (currentTarget != null) InspectTarget(currentTarget);
                    break;
                case RayToolMode.Teleport:
                    if (lastHitValid) TeleportToPoint(lastHitPoint);
                    break;
                case RayToolMode.Spawn:
                    if (lastHitValid) SpawnAtPoint(lastHitPoint);
                    break;
            }
        }

        private static void UpdateTarget()
        {
            GameObject newTarget = null;
            lastHitValid = false;

            Camera cam = GetCamera();
            if (cam != null)
            {
                Ray ray = cam.ScreenPointToRay(Input.mousePosition);
                RaycastHit hit;

                if (Physics.Raycast(ray, out hit, duplicateDistance))
                {
                    lastHitValid = true;
                    lastHitPoint = hit.point;

                    // Определяем цель в зависимости от режима
                    switch (mode)
                    {
                        case RayToolMode.Duplicate:
                            newTarget = ResolveItemObject(hit.collider.gameObject);
                            break;

                        case RayToolMode.Delete:
                            newTarget = ResolveItemObject(hit.collider.gameObject);
                            break;

                        case RayToolMode.Kill:
                            newTarget = ResolveMonsterOrPlayerObject(hit.collider.gameObject);
                            break;

                        case RayToolMode.Freeze:
                            newTarget = ResolveItemObject(hit.collider.gameObject);
                            if (newTarget == null)
                            {
                                newTarget = ResolveMonsterOrPlayerObject(hit.collider.gameObject);
                            }
                            break;

                        case RayToolMode.Grab:
                            newTarget = ResolveItemObject(hit.collider.gameObject);
                            if (newTarget == null)
                            {
                                newTarget = ResolveMonsterOrPlayerObject(hit.collider.gameObject);
                            }
                            break;

                        case RayToolMode.Inspect:
                            newTarget = hit.collider.gameObject;
                            break;

                        case RayToolMode.Teleport:
                        case RayToolMode.Spawn:
                            newTarget = null;
                            break;

                        default:
                            newTarget = ResolveItemObject(hit.collider.gameObject);
                            break;
                    }

                    // Если цель найдена и это не Teleport/Spawn - фиксируем индикатор на ней
                    if (newTarget != null && mode != RayToolMode.Teleport && mode != RayToolMode.Spawn)
                    {
                        fixedTarget = newTarget;
                        UpdateIndicatorOnTarget(newTarget);
                    }
                    else if (mode == RayToolMode.Teleport || mode == RayToolMode.Spawn)
                    {
                        // Для Teleport/Spawn показываем индикатор в точке
                        fixedTarget = null;
                        UpdateIndicator(hit.point, 0.1f);
                    }

                    if (debugLogging && Time.frameCount % 30 == 0)
                    {
                        MainController.logger.LogInfo($"🎯 Raycast попал в: {hit.collider.gameObject.name} (режим: {mode})");
                    }
                }
                else
                {
                    // Если луч никуда не попал - скрываем индикатор
                    HideIndicator();

                    if (debugLogging && Time.frameCount % 60 == 0)
                    {
                        MainController.logger.LogInfo("🎯 Raycast ни во что не попал");
                    }
                }
            }

            if (newTarget != currentTarget)
            {
                ClearHighlight();
                currentTarget = newTarget;

                if (currentTarget != null)
                {
                    HighlightObject(currentTarget);
                }
            }
        }

        private static GameObject ResolveItemObject(GameObject hitObject)
        {
            if (IsItemObject(hitObject))
            {
                return hitObject;
            }

            if (hitObject.transform.parent != null)
            {
                GameObject parent = hitObject.transform.parent.gameObject;
                if (IsItemObject(parent))
                {
                    return parent;
                }
            }

            GameObject root = hitObject.transform.root.gameObject;
            if (root != hitObject && IsItemObject(root))
            {
                return root;
            }

            return null;
        }

        private static GameObject ResolveMonsterOrPlayerObject(GameObject hitObject)
        {
            Player player = hitObject.GetComponent<Player>();
            if (player == null) player = hitObject.GetComponentInParent<Player>();

            if (player != null)
            {
                return player.gameObject;
            }

            return null;
        }

        private static bool IsItemObject(GameObject obj)
        {
            if (obj == null) return false;

            if (obj.GetComponent<ItemInstance>() != null)
                return true;

            if (obj.GetComponent<Pickup>() != null)
                return true;

            if (obj.GetComponent<Item>() != null)
                return true;

            ItemInstance childItem = obj.GetComponentInChildren<ItemInstance>();
            if (childItem != null) return true;

            Pickup childPickup = obj.GetComponentInChildren<Pickup>();
            if (childPickup != null) return true;

            return false;
        }

        private static void HighlightObject(GameObject obj)
        {
            try
            {
                if (obj == null || highlightMaterial == null) return;

                GameObject highlightObj = new GameObject("Highlight");
                highlightObj.transform.SetParent(obj.transform);
                highlightObj.transform.localPosition = Vector3.zero;
                highlightObj.transform.localRotation = Quaternion.identity;
                highlightObj.transform.localScale = Vector3.one;

                Renderer renderer = obj.GetComponentInChildren<Renderer>();
                if (renderer != null)
                {
                    Bounds bounds = renderer.bounds;
                    Vector3 size = bounds.size + Vector3.one * 0.05f;

                    GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    cube.transform.SetParent(highlightObj.transform);
                    cube.transform.localPosition = Vector3.zero;
                    cube.transform.localRotation = Quaternion.identity;
                    cube.transform.localScale = size;

                    UnityEngine.Object.Destroy(cube.GetComponent<Collider>());

                    Renderer cubeRenderer = cube.GetComponent<Renderer>();
                    if (cubeRenderer != null)
                    {
                        cubeRenderer.material = new Material(highlightMaterial);
                        cubeRenderer.material.color = GetHighlightColorForMode(mode);
                        cubeRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                        cubeRenderer.receiveShadows = false;
                    }
                }

                highlightObject = highlightObj;
            }
            catch (Exception ex)
            {
                MainController.logger.LogError($"Ошибка подсветки: {ex.Message}");
            }
        }

        private static void ClearHighlight()
        {
            if (highlightObject != null)
            {
                UnityEngine.Object.Destroy(highlightObject);
                highlightObject = null;
            }

            foreach (var kvp in originalMaterials)
            {
                if (kvp.Key != null)
                {
                    Renderer renderer = kvp.Key.GetComponent<Renderer>();
                    if (renderer != null)
                    {
                        renderer.material = kvp.Value;
                    }
                }
            }
            originalMaterials.Clear();
        }

        // ==================== DUPLICATE ====================

        private static void DuplicateItem(GameObject target)
        {
            if (target == null) return;

            try
            {
                Camera cam = GetCamera();
                if (cam == null) return;

                Vector3 spawnPos = cam.transform.position + cam.transform.forward * 2.5f;
                spawnPos.y += 0.5f;

                Collider[] colliders = Physics.OverlapSphere(spawnPos, 0.5f);
                if (colliders.Length > 0)
                {
                    spawnPos += Vector3.up * 1f;
                }

                ItemInstance itemInstance = target.GetComponent<ItemInstance>();
                if (itemInstance == null && target.transform.parent != null)
                {
                    itemInstance = target.transform.parent.GetComponent<ItemInstance>();
                }
                if (itemInstance == null)
                {
                    itemInstance = target.GetComponentInChildren<ItemInstance>();
                }

                if (itemInstance != null && itemInstance.item != null && Player.localPlayer != null)
                {
                    Player.localPlayer.RequestCreatePickup(
                        itemInstance.item,
                        new ItemInstanceData(Guid.NewGuid()),
                        spawnPos,
                        Quaternion.identity
                    );
                    MainController.logger.LogInfo($"✅ Дублирован предмет: {itemInstance.item.name}");
                    Notification.Info("Duplicate", $"✅ Duplicated: {itemInstance.item.name}", NotificationDuration.med);
                    return;
                }

                GameObject duplicate = UnityEngine.Object.Instantiate(target, spawnPos, Quaternion.identity);
                duplicate.transform.localScale = target.transform.localScale;

                PhotonView photonView = duplicate.GetComponent<PhotonView>();
                if (photonView != null)
                {
                    UnityEngine.Object.Destroy(photonView);
                }

                Rigidbody rb = duplicate.GetComponent<Rigidbody>();
                if (rb == null)
                {
                    rb = duplicate.AddComponent<Rigidbody>();
                    rb.mass = 1f;
                    rb.useGravity = true;
                }

                MainController.logger.LogInfo($"✅ Дублирован предмет: {target.name}");
                Notification.Info("Duplicate", $"✅ Duplicated: {target.name}", NotificationDuration.med);
            }
            catch (Exception ex)
            {
                MainController.logger.LogError($"❌ Ошибка дублирования: {ex.Message}");
                Notification.Error("Duplicate", "❌ Failed to duplicate!", NotificationDuration.med);
            }
        }

        // ==================== DELETE ====================

        private static void DeleteItem(GameObject target)
        {
            if (target == null) return;

            try
            {
                string name = target.name;
                PhotonView pv = target.GetComponent<PhotonView>();
                if (pv == null) pv = target.GetComponentInParent<PhotonView>();

                if (pv != null)
                {
                    if (pv.IsMine || PhotonNetwork.IsMasterClient)
                    {
                        PhotonNetwork.Destroy(pv.gameObject);
                    }
                    else
                    {
                        UnityEngine.Object.Destroy(pv.gameObject);
                    }
                }
                else
                {
                    UnityEngine.Object.Destroy(target);
                }

                ClearHighlight();
                currentTarget = null;
                HideIndicator();

                MainController.logger.LogInfo($"🗑️ Удалён объект: {name}");
                Notification.Info("Delete", $"🗑️ Deleted: {name}", NotificationDuration.med);
            }
            catch (Exception ex)
            {
                MainController.logger.LogError($"❌ Ошибка удаления: {ex.Message}");
                Notification.Error("Delete", "❌ Failed to delete!", NotificationDuration.med);
            }
        }

        // ==================== TELEPORT ====================

        private static void TeleportToPoint(Vector3 point)
        {
            try
            {
                if (Player.localPlayer == null) return;

                Vector3 dest = point + Vector3.up * 0.15f;
                Player.localPlayer.transform.position = dest;

                MainController.logger.LogInfo($"🌀 Телепорт в точку: {dest}");
                Notification.Info("Teleport", "🌀 Teleported", NotificationDuration.sh);
            }
            catch (Exception ex)
            {
                MainController.logger.LogError($"❌ Ошибка телепортации: {ex.Message}");
                Notification.Error("Teleport", "❌ Teleport failed!", NotificationDuration.med);
            }
        }

        // ==================== KILL ====================

        private static void KillTarget(GameObject target)
        {
            if (target == null) return;

            try
            {
                Player player = target.GetComponent<Player>();
                if (player == null) player = target.GetComponentInParent<Player>();

                if (player == null || player.data == null)
                {
                    if (debugLogging) MainController.logger.LogInfo($"🎯 '{target.name}' не Player/монстр — Kill невозможен");
                    return;
                }

                player.data.health = 0;

                if (!player.data.dead)
                {
                    try
                    {
                        MethodInfo method = player.GetType().GetMethod("CallDie", BindingFlags.Instance | BindingFlags.NonPublic);
                        if (method != null)
                        {
                            method.Invoke(player, null);
                        }
                    }
                    catch (Exception ex)
                    {
                        if (debugLogging) MainController.logger.LogInfo($"CallDie не сработал через рефлексию: {ex.Message}");
                    }
                }

                string label = player.ai ? $"монстр {player.name}" : $"игрок {player.name}";
                MainController.logger.LogInfo($"💀 Убит: {label}");
                Notification.Info("Kill", $"💀 Killed: {player.name}", NotificationDuration.med);
            }
            catch (Exception ex)
            {
                MainController.logger.LogError($"❌ Ошибка Kill: {ex.Message}");
                Notification.Error("Kill", "❌ Failed to kill!", NotificationDuration.med);
            }
        }

        // ==================== INSPECT ====================

        private static void InspectTarget(GameObject target)
        {
            if (target == null) return;

            try
            {
                LastInspectLines.Clear();
                LastInspectLines.Add($"Name: {target.name}");
                LastInspectLines.Add($"Tag: {target.tag}");
                LastInspectLines.Add($"Layer: {LayerMask.LayerToName(target.layer)}");

                if (target.transform.parent != null)
                {
                    LastInspectLines.Add($"Parent: {target.transform.parent.name}");
                }

                Component[] components = target.GetComponents<Component>();
                LastInspectLines.Add($"Components ({components.Length}):");
                foreach (Component c in components)
                {
                    if (c != null) LastInspectLines.Add(" • " + c.GetType().Name);
                }

                MainController.logger.LogInfo($"🔍 Inspect: {target.name} ({components.Length} компонентов)");
            }
            catch (Exception ex)
            {
                MainController.logger.LogError($"❌ Ошибка инспекции: {ex.Message}");
            }
        }

        // ==================== FREEZE ====================

        private static void ToggleFreeze(GameObject target)
        {
            if (target == null) return;

            try
            {
                Rigidbody rb = target.GetComponent<Rigidbody>();
                if (rb == null) rb = target.GetComponentInParent<Rigidbody>();

                if (rb != null)
                {
                    GameObject key = rb.gameObject;

                    if (frozenObjects.TryGetValue(key, out FrozenState state))
                    {
                        rb.isKinematic = state.wasKinematic;
                        rb.constraints = state.constraints;
                        frozenObjects.Remove(key);

                        MainController.logger.LogInfo($"🧊 Разморожен: {key.name}");
                        Notification.Info("Freeze", $"🧊 Unfrozen: {key.name}", NotificationDuration.sh);
                    }
                    else
                    {
                        frozenObjects[key] = new FrozenState { wasKinematic = rb.isKinematic, constraints = rb.constraints };
                        rb.constraints = RigidbodyConstraints.FreezeAll;

                        MainController.logger.LogInfo($"🧊 Заморожен: {key.name}");
                        Notification.Info("Freeze", $"🧊 Frozen: {key.name}", NotificationDuration.sh);
                    }
                    return;
                }

                Player player = target.GetComponent<Player>();
                if (player == null) player = target.GetComponentInParent<Player>();

                if (player != null && player.refs != null && player.refs.view != null)
                {
                    if (frozenMonsters.Contains(player))
                    {
                        player.refs.view.RPC("RPCA_SlowFor", RpcTarget.All, new object[] { 1f, 0f });
                        frozenMonsters.Remove(player);
                        MainController.logger.LogInfo($"🧊 Разморожен: {player.name}");
                        Notification.Info("Freeze", $"🧊 Unfrozen: {player.name}", NotificationDuration.sh);
                    }
                    else
                    {
                        player.refs.view.RPC("RPCA_SlowFor", RpcTarget.All, new object[] { 0.001f, 999f });
                        frozenMonsters.Add(player);
                        MainController.logger.LogInfo($"🧊 Заморожен: {player.name}");
                        Notification.Info("Freeze", $"🧊 Frozen: {player.name}", NotificationDuration.sh);
                    }
                }
            }
            catch (Exception ex)
            {
                MainController.logger.LogError($"❌ Ошибка Freeze: {ex.Message}");
            }
        }

        // ==================== SPAWN ====================

        private static void SpawnAtPoint(Vector3 point)
        {
            try
            {
                if (Player.localPlayer == null) return;
                if (string.IsNullOrEmpty(SpawnItemName)) return;

                Item foundItem = FindItemAssetByName(SpawnItemName);
                if (foundItem == null)
                {
                    MainController.logger.LogError($"Предмет для спавна не найден: {SpawnItemName}");
                    Notification.Error("Spawn", $"❌ Item not found: {SpawnItemName}", NotificationDuration.med);
                    return;
                }

                Vector3 spawnPos = point + Vector3.up * 0.3f;
                Player.localPlayer.RequestCreatePickup(foundItem, new ItemInstanceData(Guid.NewGuid()), spawnPos, Quaternion.identity);

                MainController.logger.LogInfo($"✨ Заспавнен предмет '{SpawnItemName}'");
                Notification.Info("Spawn", $"✨ Spawned: {SpawnItemName}", NotificationDuration.med);
            }
            catch (Exception ex)
            {
                MainController.logger.LogError($"❌ Ошибка спавна: {ex.Message}");
                Notification.Error("Spawn", "❌ Failed to spawn!", NotificationDuration.med);
            }
        }

        private static string CleanName(string name)
        {
            return name.Contains("(Clone)") ? name.Replace("(Clone)", "").Trim() : name;
        }

        private static Item FindItemAssetByName(string itemName)
        {
            ItemInstance[] allItemInstances = UnityEngine.Object.FindObjectsOfType<ItemInstance>();
            foreach (ItemInstance ii in allItemInstances)
            {
                if (ii != null && ii.item != null && CleanName(ii.item.name) == itemName)
                    return ii.item;
            }

            Item[] allItems = Resources.FindObjectsOfTypeAll<Item>();
            foreach (Item item in allItems)
            {
                if (item != null && CleanName(item.name) == itemName)
                    return item;
            }

            Item[] sceneItems = UnityEngine.Object.FindObjectsOfType<Item>();
            foreach (Item item in sceneItems)
            {
                if (item != null && CleanName(item.name) == itemName)
                    return item;
            }

            return null;
        }

        // ==================== GRAB ====================

        private static void HandleGrabInput()
        {
            if (Input.GetMouseButtonDown(0) && currentTarget != null && grabbedObject == null)
            {
                StartGrab(currentTarget);
            }

            if (grabbedObject != null)
            {
                if (Input.GetMouseButton(0))
                {
                    UpdateGrabPosition();
                }
                else
                {
                    ReleaseGrab();
                }
            }
        }

        private static void StartGrab(GameObject obj)
        {
            try
            {
                Player player = obj.GetComponent<Player>();
                if (player == null) player = obj.GetComponentInParent<Player>();

                if (player != null)
                {
                    isGrabbingCharacter = true;
                    grabbedTransform = player.transform;
                    grabbedObject = player.gameObject;

                    Camera cam1 = GetCamera();
                    if (cam1 != null)
                    {
                        grabDistance = Vector3.Distance(cam1.transform.position, grabbedTransform.position);
                        grabOffset = grabbedTransform.position - cam1.transform.position;
                    }

                    CharacterController cc = player.GetComponent<CharacterController>();
                    if (cc != null)
                    {
                        cc.enabled = false;
                    }

                    if (debugLogging) MainController.logger.LogInfo($"✋ Захвачен персонаж: {player.name} (ai: {player.ai})");
                    return;
                }

                Rigidbody rb = obj.GetComponent<Rigidbody>();
                if (rb == null) rb = obj.GetComponentInParent<Rigidbody>();
                if (rb == null) rb = obj.GetComponentInChildren<Rigidbody>();

                if (rb == null)
                {
                    if (debugLogging) MainController.logger.LogInfo($"🎯 У '{obj.name}' нет Rigidbody — Grab невозможен");
                    return;
                }

                isGrabbingCharacter = false;
                grabbedRigidbody = rb;
                grabbedObject = rb.gameObject;
                grabbedUsedGravity = rb.useGravity;

                rb.useGravity = false;
                rb.drag = 6f;
                rb.angularDrag = 6f;

                Camera cam = GetCamera();
                grabDistance = cam != null
                    ? Vector3.Distance(cam.transform.position, grabbedObject.transform.position)
                    : 2.5f;

                if (debugLogging) MainController.logger.LogInfo($"✋ Захвачен объект: {grabbedObject.name}");
            }
            catch (Exception ex)
            {
                MainController.logger.LogError($"❌ Ошибка захвата объекта: {ex.Message}");
            }
        }

        private static void UpdateGrabPosition()
        {
            Camera cam = GetCamera();
            if (cam == null)
            {
                ReleaseGrab();
                return;
            }

            if (Mathf.Abs(Input.mouseScrollDelta.y) > 0.01f)
            {
                grabDistance = Mathf.Clamp(grabDistance + Input.mouseScrollDelta.y * 0.5f, 1f, duplicateDistance);
            }

            Vector3 targetPos = cam.transform.position + cam.transform.forward * grabDistance;

            if (isGrabbingCharacter && grabbedTransform != null)
            {
                grabbedTransform.position = Vector3.Lerp(grabbedTransform.position, targetPos, Time.deltaTime * 15f);
            }
            else if (!isGrabbingCharacter && grabbedRigidbody != null)
            {
                Vector3 toTarget = targetPos - grabbedRigidbody.position;
                grabbedRigidbody.velocity = toTarget * 12f;
            }
        }

        private static void ReleaseGrab()
        {
            if (isGrabbingCharacter && grabbedObject != null)
            {
                Player player = grabbedObject.GetComponent<Player>();
                if (player != null)
                {
                    CharacterController cc = player.GetComponent<CharacterController>();
                    if (cc != null)
                    {
                        cc.enabled = true;
                    }
                    if (debugLogging) MainController.logger.LogInfo($"✋ Персонаж отпущен: {player.name}");
                }
            }

            if (grabbedRigidbody != null)
            {
                grabbedRigidbody.useGravity = grabbedUsedGravity;
                grabbedRigidbody.drag = 0f;
                grabbedRigidbody.angularDrag = 0.05f;

                if (debugLogging) MainController.logger.LogInfo($"✋ Объект отпущен: {grabbedObject.name}");
            }

            grabbedObject = null;
            grabbedRigidbody = null;
            grabbedTransform = null;
            isGrabbingCharacter = false;
        }

        // ==================== CLEANUP ====================

        public static void Cleanup()
        {
            ClearHighlight();
            ReleaseGrab();
            HideIndicator();
            DestroyIndicator();
            fixedTarget = null;

            foreach (var kvp in frozenObjects)
            {
                if (kvp.Key != null)
                {
                    Rigidbody rb = kvp.Key.GetComponent<Rigidbody>();
                    if (rb != null)
                    {
                        rb.isKinematic = kvp.Value.wasKinematic;
                        rb.constraints = kvp.Value.constraints;
                    }
                }
            }
            frozenObjects.Clear();

            foreach (Player player in frozenMonsters)
            {
                if (player != null && player.refs != null && player.refs.view != null)
                {
                    try { player.refs.view.RPC("RPCA_SlowFor", RpcTarget.All, new object[] { 1f, 0f }); }
                    catch { }
                }
            }
            frozenMonsters.Clear();

            if (highlightMaterial != null)
            {
                UnityEngine.Object.Destroy(highlightMaterial);
                highlightMaterial = null;
            }

            cachedCamera = null;
            currentTarget = null;
            initialized = false;
            MainController.logger.LogInfo("🎯 DuplicateController очищен");
        }
    }
}