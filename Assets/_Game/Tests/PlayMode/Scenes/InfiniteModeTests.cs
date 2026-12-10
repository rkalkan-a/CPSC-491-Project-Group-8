
#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DungeonCrawler.Rooms;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace DungeonCrawler.Tests
{
    public class InfiniteModeTests
    {
        private const int ExpectedRoomCount = 6;
        private const string PrefabPath = "Assets/_Game/Prefabs/";

        private Scene testScene;
        private RoomGenerator generator;
        private Random.State previousRandomState;
        private float previousTimeScale;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            previousRandomState = Random.state;
            previousTimeScale = Time.timeScale;
            Time.timeScale = 1f;

            var runner = GameObject.Find("Code-based tests runner");
            var runnerScene = runner != null ? runner.scene : default;

            testScene = SceneManager.CreateScene(
                "InfiniteModeTests_" + System.Guid.NewGuid().ToString("N")
            );

            SceneManager.SetActiveScene(testScene);

            for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
            {
                var other = SceneManager.GetSceneAt(i);

                if (other != testScene &&
                    other != runnerScene &&
                    other.isLoaded)
                {
                    yield return SceneManager.UnloadSceneAsync(other);
                }
            }

            generator = new GameObject("TestRoomGenerator")
                .AddComponent<RoomGenerator>();

            generator.enabled = false;

            var settings = new SerializedObject(generator);

            settings.FindProperty("startRoomPrefab")
                .objectReferenceValue = LoadRoom("Room_01");

            var prefabs = settings.FindProperty("roomPrefabs");
            prefabs.arraySize = 2;

            prefabs.GetArrayElementAtIndex(0)
                .objectReferenceValue = LoadRoom("Room_02");

            prefabs.GetArrayElementAtIndex(1)
                .objectReferenceValue = LoadRoom("Room_03");

            settings.FindProperty("roomCount")
                .intValue = ExpectedRoomCount;

            settings.FindProperty("roomSpacing")
                .vector2Value = new Vector2(20f, 13f);

            var exitPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                PrefabPath + "InfiniteFloorExit.prefab"
            );

            Assert.IsNotNull(exitPrefab);

            settings.FindProperty("floorExitPrefab")
                .objectReferenceValue = exitPrefab;

            settings.FindProperty("floorExitOffset")
                .vector2Value = Vector2.zero;

            settings.ApplyModifiedPropertiesWithoutUndo();

            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (testScene.IsValid() && testScene.isLoaded)
            {
                foreach (var root in testScene.GetRootGameObjects())
                    Object.Destroy(root);
            }

            yield return null;

            Random.state = previousRandomState;
            Time.timeScale = previousTimeScale;
        }

        private static Room LoadRoom(string roomName)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                PrefabPath + "Rooms/" + roomName + ".prefab"
            );

            Assert.IsNotNull(prefab, roomName + " prefab is missing.");

            var room = prefab.GetComponent<Room>();

            Assert.IsNotNull(room);

            return room;
        }

        private Room[] GenerateFloor(int seed = 170)
        {
            Random.InitState(seed);
            generator.Generate();

            return generator.GetComponentsInChildren<Room>(true);
        }

        private static HashSet<Room> GetReachableRooms(Room start)
        {
            var visited = new HashSet<Room>();
            var pending = new Queue<Room>();

            visited.Add(start);
            pending.Enqueue(start);

            while (pending.Count > 0)
            {
                var room = pending.Dequeue();

                foreach (var door in room.Doors)
                {
                    if (door.TargetDoor == null)
                        continue;

                    var target = door.TargetDoor.Room;

                    if (target != null && visited.Add(target))
                        pending.Enqueue(target);
                }
            }

            return visited;
        }

        [Test]
        public void Generation_CreatesExpectedRoomCount()
        {
            var rooms = GenerateFloor();

            Assert.AreEqual(ExpectedRoomCount, rooms.Length);
        }

        [Test]
        public void Generation_CreatesUniqueRoomIdsAndPositions()
        {
            var rooms = GenerateFloor();

            Assert.AreEqual(
                rooms.Length,
                rooms.Select(room => room.RoomId).Distinct().Count()
            );

            Assert.AreEqual(
                rooms.Length,
                rooms.Select(room => room.Center).Distinct().Count()
            );
        }

        [Test]
        public void Generation_RoomsDoNotOverlap()
        {
            var rooms = GenerateFloor();

            for (int i = 0; i < rooms.Length; i++)
            {
                for (int j = i + 1; j < rooms.Length; j++)
                {
                    Assert.IsFalse(
                        rooms[i].WorldBounds.Intersects(
                            rooms[j].WorldBounds
                        ),
                        rooms[i].RoomId + " overlaps " + rooms[j].RoomId
                    );
                }
            }
        }

        [Test]
        public void Doors_ConnectionsAreBidirectional()
        {
            var rooms = GenerateFloor();
            int connections = 0;

            foreach (var room in rooms)
            {
                foreach (var door in room.Doors)
                {
                    if (!door.IsConnected)
                        continue;

                    connections++;

                    Assert.AreSame(
                        door,
                        door.TargetDoor.TargetDoor
                    );

                    Assert.AreEqual(
                        door.Side.Opposite(),
                        door.TargetDoor.Side
                    );

                    Assert.AreNotSame(room, door.TargetDoor.Room);
                    CollectionAssert.Contains(rooms, door.TargetDoor.Room);
                }
            }

            Assert.Greater(connections, 0);
        }

        [Test]
        public void Generation_AllRoomsAreReachable()
        {
            var rooms = GenerateFloor();
            var start = rooms.Single(room => room.RoomId == "Room_01");

            Assert.AreEqual(
                rooms.Length,
                GetReachableRooms(start).Count
            );
        }

        [Test]
        public void Doors_DisconnectedDoorsHaveDisabledColliders()
        {
            var rooms = GenerateFloor();
            int disconnectedDoors = 0;

            foreach (var room in rooms)
            {
                foreach (var door in room.Doors)
                {
                    var collider = door.GetComponent<Collider2D>();

                    Assert.IsNotNull(collider);

                    if (!door.IsConnected)
                        disconnectedDoors++;

                    Assert.AreEqual(
                        door.IsConnected,
                        collider.enabled,
                        room.RoomId + ": " + door.Side
                    );
                }
            }

            Assert.Greater(disconnectedDoors, 0);
        }

        [Test]
        public void FloorExit_OneAccessibleExitIsGenerated()
        {
            var rooms = GenerateFloor();

            var exits = generator
                .GetComponentsInChildren<InfiniteFloorExit>(true);

            Assert.AreEqual(1, exits.Length);

            var exitRoom = exits[0].GetComponentInParent<Room>();
            var start = rooms.Single(room => room.RoomId == "Room_01");

            Assert.IsNotNull(exitRoom);
            Assert.AreNotSame(start, exitRoom);
            Assert.IsTrue(GetReachableRooms(start).Contains(exitRoom));

            Assert.IsTrue(
                exitRoom.Contains((Vector2)exits[0].transform.position)
            );

            var collider = exits[0].GetComponent<Collider2D>();

            Assert.IsNotNull(collider);
            Assert.IsTrue(collider.enabled);
            Assert.IsTrue(collider.isTrigger);
        }

        [TestCase(1)]
        [TestCase(42)]
        [TestCase(170)]
        [TestCase(491)]
        [TestCase(2026)]
        public void Generation_MultipleSeedsProduceValidFloors(int seed)
        {
            var rooms = GenerateFloor(seed);

            Assert.AreEqual(ExpectedRoomCount, rooms.Length);

            Assert.AreEqual(
                ExpectedRoomCount,
                rooms.Select(room => room.Center).Distinct().Count()
            );

            var start = rooms.Single(room => room.RoomId == "Room_01");

            Assert.AreEqual(
                ExpectedRoomCount,
                GetReachableRooms(start).Count
            );

            var exits = generator
                .GetComponentsInChildren<InfiniteFloorExit>(true);

            Assert.AreEqual(1, exits.Length);

            Assert.IsTrue(
                GetReachableRooms(start).Contains(
                    exits[0].GetComponentInParent<Room>()
                )
            );
        }
    }
}
#endif
