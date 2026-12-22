using System;
using System.Collections.Generic;
using UnityEngine;

namespace Soroka.Core
{
    [Serializable]
    public class EnvironmentObject
    {
        /// <summary>Unique inside its environment, for example "coin_1". Written to the events file.</summary>
        public string id = "";

        public RehabObjectType type;
        public ObjectSize size;

        /// <summary>Lower numbers must be collected first. Equal numbers: any order. 0: no rule.</summary>
        public int collectionOrder;

        // Relative to the room anchor, never world coordinates.
        public Vector3 position;
        public Quaternion rotation = Quaternion.identity;
    }

    /// <summary>
    /// What is in the room for one round. Every mode produces this, and Preset saves it as JSON.
    /// </summary>
    [Serializable]
    public class EnvironmentData
    {
        public const int CurrentFormatVersion = 1;

        public int formatVersion = CurrentFormatVersion;

        /// <summary>Identity of the scanned room, so that loading in another room can show a warning.</summary>
        public string roomId = "";

        public List<EnvironmentObject> objects = new List<EnvironmentObject>();

        /// <summary>Adds an object and gives it the next free id.</summary>
        public EnvironmentObject Add(RehabObjectType type, ObjectSize size, int collectionOrder, Vector3 position, Quaternion rotation)
        {
            string prefix = LogNames.Of(type) + "_";
            int number = 1;
            while (objects.Exists(o => o.id == prefix + number)) number++;

            var added = new EnvironmentObject
            {
                id = prefix + number,
                type = type,
                size = size,
                collectionOrder = collectionOrder,
                position = position,
                rotation = rotation
            };
            objects.Add(added);
            return added;
        }

        public int CountOf(RehabObjectType type)
        {
            int count = 0;
            foreach (EnvironmentObject o in objects)
            {
                if (o.type == type) count++;
            }
            return count;
        }

        /// <summary>Returns readable problems. An empty list means the environment can be used.</summary>
        public List<string> Validate()
        {
            var errors = new List<string>();

            if (formatVersion < 1 || formatVersion > CurrentFormatVersion)
            {
                errors.Add($"Environment format {formatVersion} is not supported (this app supports up to {CurrentFormatVersion}).");
            }

            if (objects == null)
            {
                errors.Add("The environment has no object list.");
                return errors;
            }

            var ids = new HashSet<string>();
            foreach (EnvironmentObject o in objects)
            {
                if (o == null)
                {
                    errors.Add("The environment contains an empty object.");
                    continue;
                }

                if (string.IsNullOrEmpty(o.id)) errors.Add("An object has no id.");
                else if (!ids.Add(o.id)) errors.Add($"The object id '{o.id}' is used more than once.");

                if (!Enum.IsDefined(typeof(RehabObjectType), o.type)) errors.Add($"Object '{o.id}' has an unknown type.");
                if (!Enum.IsDefined(typeof(ObjectSize), o.size)) errors.Add($"Object '{o.id}' has an unknown size.");
                if (o.type == RehabObjectType.Coin && o.size == ObjectSize.None) errors.Add($"Coin '{o.id}' has no size.");
                if (o.collectionOrder < 0) errors.Add($"Object '{o.id}' has a negative collection order.");
            }

            return errors;
        }

        public string ToJson() => JsonUtility.ToJson(this, true);

        /// <summary>Reads a saved environment. Returns false with a readable error instead of throwing.</summary>
        public static bool TryFromJson(string json, out EnvironmentData data, out string error)
        {
            data = null;
            error = null;

            EnvironmentData loaded;
            try
            {
                loaded = JsonUtility.FromJson<EnvironmentData>(json);
            }
            catch (ArgumentException e)
            {
                error = "The saved environment is not valid JSON: " + e.Message;
                return false;
            }

            if (loaded == null)
            {
                error = "The saved environment is empty.";
                return false;
            }

            List<string> problems = loaded.Validate();
            if (problems.Count > 0)
            {
                error = string.Join(" ", problems);
                return false;
            }

            data = loaded;
            return true;
        }
    }
}
