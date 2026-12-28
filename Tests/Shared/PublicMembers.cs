using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace Kriona.Tests
{
	/// <summary>
	/// Lists the public members of a class other mods are built against, so a mod's tests can check that none is removed
	/// or changed
	/// </summary>
	internal static class PublicMembers
	{
		private const BindingFlags Members = BindingFlags.Public | BindingFlags.Static | BindingFlags.Instance | BindingFlags.DeclaredOnly;

		/// <summary>
		/// Writes a type the way code does
		/// </summary>
		/// <param name="type">The type</param>
		/// <returns>Its name, with the types it's made with</returns>
		private static string Name(Type type)
		{
			if (!type.IsGenericType)
			{
				return(type.Name.TrimEnd('&'));
			}
			return(type.Name.Substring(0, type.Name.IndexOf('`')) + "<" + string.Join(", ", type.GetGenericArguments().Select(Name)) + ">");
		}

		/// <summary>
		/// Writes a parameter the way code does
		/// </summary>
		/// <param name="parameter">The parameter</param>
		/// <returns>Its type and name</returns>
		private static string Describe(ParameterInfo parameter)
		{
			string kind = (parameter.IsOut ? "out " : (parameter.IsDefined(typeof(ParamArrayAttribute)) ? "params " : ""));
			return(kind + Name(parameter.ParameterType) + " " + parameter.Name);
		}

		/// <summary>
		/// Writes a field the way code does, with its value when it's a constant
		/// </summary>
		/// <param name="field">The field</param>
		/// <returns>Its type, name and value</returns>
		private static string Describe(FieldInfo field)
		{
			return(Name(field.FieldType) + " " + field.Name + (field.IsLiteral ? " = " + field.GetRawConstantValue() : ""));
		}

		/// <summary>
		/// Lists a class's public members, but for its constructors
		/// </summary>
		/// <param name="type">The class</param>
		/// <returns>The members, sorted</returns>
		public static List<string> List(Type type)
		{
			List<string> members = new List<string>();
			members.AddRange(type.GetFields(Members).Select(Describe));
			members.AddRange(type.GetEvents(Members).Select((EventInfo one) => "event " + Name(one.EventHandlerType) + " " + one.Name));
			members.AddRange(type.GetProperties(Members).Select((PropertyInfo property) => Name(property.PropertyType) + " " + property.Name + " {" + ((property.GetGetMethod() != null) ? " get;" : "") + ((property.GetSetMethod() != null) ? " set;" : "") + " }"));
			members.AddRange(type.GetMethods(Members).Where((MethodInfo method) => !method.IsSpecialName).Select((MethodInfo method) => Name(method.ReturnType) + " " + method.Name + "(" + string.Join(", ", method.GetParameters().Select(Describe)) + ")"));
			members.Sort(StringComparer.Ordinal);
			return(members);
		}
	}
}
