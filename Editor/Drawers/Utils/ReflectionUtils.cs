using System;
using System.Collections;
using System.Reflection;

namespace EgorLin.Keys.Editor.Drawers.Utils
{
	public static class ReflectionUtils
	{
		private const BindingFlags Flags =
			BindingFlags.Instance |
			BindingFlags.NonPublic |
			BindingFlags.Public;

		public static FieldInfo GetFieldInfo(Type type, string propertyPath)
		{
			if (type == null || string.IsNullOrEmpty(propertyPath) || propertyPath.Contains('.') || propertyPath.Contains('['))
			{
				return null;
			}

			return FindField(type, propertyPath);
		}

		public static object ResolveValue(object root, string propertyPath)
		{
			if (root == null || string.IsNullOrEmpty(propertyPath))
			{
				return null;
			}

			var normalized = propertyPath.Replace(".Array.data[", "[");
			var elements = normalized.Split('.');
			object current = root;

			for (int i = 0; i < elements.Length; i++)
			{
				if (current == null)
				{
					return null;
				}

				var element = elements[i];
				var bracketIdx = element.IndexOf('[');
				if (bracketIdx >= 0)
				{
					var fieldName = element.Substring(0, bracketIdx);
					var indexStr = element.Substring(bracketIdx + 1, element.Length - bracketIdx - 2);
					if (!int.TryParse(indexStr, out var index))
					{
						return null;
					}

					var fi = FindField(current.GetType(), fieldName);
					if (fi == null)
					{
						return null;
					}

					var listObj = fi.GetValue(current) as IList;
					if (listObj == null || index < 0 || index >= listObj.Count)
					{
						return null;
					}

					current = listObj[index];
				}
				else
				{
					var fi = FindField(current.GetType(), element);
					if (fi == null)
					{
						return null;
					}

					current = fi.GetValue(current);
				}
			}

			return current;
		}

		private static FieldInfo FindField(Type type, string name)
		{
			var t = type;
			while (t != null && t != typeof(object))
			{
				var fi = t.GetField(name, Flags);
				if (fi != null)
				{
					return fi;
				}

				t = t.BaseType;
			}

			return null;
		}
	}
}
