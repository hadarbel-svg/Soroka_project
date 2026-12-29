using System;
using UnityEditor;
using Object = UnityEngine.Object;

namespace Soroka.EditorTools
{
    public static class SceneWiring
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

        /// <summary>Fills an Inspector list with these objects.</summary>
        public static void SetList(Object target, string field, params Object[] values)
        {
            var settings = new SerializedObject(target);
            SerializedProperty list = Find(settings, field);
            list.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
            {
                if (values[i] == null) throw new InvalidOperationException($"{target.GetType().Name}.{field}[{i}] would be left empty.");
                list.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            }
            settings.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetNumber(Object target, params (string field, float value)[] fields)
        {
            var settings = new SerializedObject(target);
            foreach ((string field, float value) in fields)
            {
                SerializedProperty property = Find(settings, field);
                if (property.propertyType == SerializedPropertyType.Boolean) property.boolValue = value != 0;
                else if (property.propertyType == SerializedPropertyType.Float) property.floatValue = value;
                else property.intValue = (int)value;
            }
            settings.ApplyModifiedPropertiesWithoutUndo();
        }

        private static SerializedProperty Find(SerializedObject settings, string field)
            => settings.FindProperty(field)
               ?? throw new InvalidOperationException($"{settings.targetObject.GetType().Name} has no field '{field}'.");
    }
}
