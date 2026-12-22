using System;
using UnityEditor;
using Object = UnityEngine.Object;

namespace Soroka.EditorTools
{
    internal static class SceneWiring
    {
        /// <summary>Fills Inspector fields by name, as if someone dragged the objects in. Stops when one is missing.</summary>
        public static void Set(Object target, params (string field, Object value)[] fields)
        {
            var settings = new SerializedObject(target);
            foreach ((string field, Object value) in fields)
            {
                if (value == null) throw new InvalidOperationException($"{target.GetType().Name}.{field} would be left empty.");
                Find(settings, field).objectReferenceValue = value;
            }
            settings.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetNumber(Object target, params (string field, int value)[] fields)
        {
            var settings = new SerializedObject(target);
            foreach ((string field, int value) in fields)
            {
                SerializedProperty property = Find(settings, field);
                if (property.propertyType == SerializedPropertyType.Boolean) property.boolValue = value != 0;
                else property.intValue = value;
            }
            settings.ApplyModifiedPropertiesWithoutUndo();
        }

        private static SerializedProperty Find(SerializedObject settings, string field)
            => settings.FindProperty(field)
               ?? throw new InvalidOperationException($"{settings.targetObject.GetType().Name} has no field '{field}'.");
    }
}
