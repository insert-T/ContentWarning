using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Content.Manager
{
    /// <summary>
    /// Единственный источник данных о состоянии сцены для всего мода.
    /// Раньше Render.cs и ESP.cs независимо вызывали FindObjectsOfType на своих
    /// таймерах — теперь все модули читают из этого кэша, сцена сканируется один раз.
    /// </summary>
    public class GameObjectManager : MonoBehaviour
    {
        private static GameObjectManager instance;
        public static GameObjectManager Instance
        {
            get
            {
                if (instance == null)
                {
                    instance = FindObjectOfType<GameObjectManager>();
                    if (instance == null)
                    {
                        GameObject obj = new GameObject("GameObjectManager");
                        instance = obj.AddComponent<GameObjectManager>();
                    }
                }
                return instance;
            }
        }

        public float collectInterval = 1f;

        public List<Bot> monsters = new List<Bot>();
        public List<Player> players = new List<Player>();
        public Player[] playersa;
        public List<Player> enemyPlayer = new List<Player>();
        public List<PlayerRagdoll> playerRagdolls = new List<PlayerRagdoll>();
        public List<ItemInstance> items = new List<ItemInstance>();
        public List<Pickup> pickups = new List<Pickup>();
        public List<Laser> lasers = new List<Laser>();
        public List<IslandUnlock> unlocks = new List<IslandUnlock>();
        public List<Sittable> sittables = new List<Sittable>();

        public DivingBell divingBell;
        public UseDivingBellButton divingBellButton;

        public Dictionary<Guid, bool> allowedSpawns = new Dictionary<Guid, bool>();
        public Dictionary<byte, object[]> allowedDroneSpawns = new Dictionary<byte, object[]>();

        private void Start()
        {
            StartCoroutine(CollectObjects());
        }

        public IEnumerator CollectObjects()
        {
            while (true)
            {
                CollectObjects(monsters);
                CollectObjects(players, obj => !obj.ai);
                playersa = players.ToArray();
                CollectObjects(enemyPlayer, obj => obj.ai);
                CollectObjects(playerRagdolls);
                CollectObjects(items);
                CollectObjects(pickups);
                CollectObjects(lasers);
                CollectObjects(unlocks);
                CollectObjects(sittables);

                divingBell = FindObjectOfType<DivingBell>();
                divingBellButton = FindObjectOfType<UseDivingBellButton>();

                yield return new WaitForSeconds(collectInterval);
            }
        }

        private void CollectObjects<T>(List<T> list, Func<T, bool> filter = null) where T : MonoBehaviour
        {
            list.Clear();
            list.AddRange(filter == null ? FindObjectsOfType<T>() : FindObjectsOfType<T>().Where(filter));
        }
    }
}