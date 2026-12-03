using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;

namespace Arranger.Model.Binary.Formats
{
	// a.k.a. Assembly in the Common Language Runtime
	class UnitOfDeployment
	{
		public static List<RichText> GetInterpretation(string fileName)
		{
			var result = new List<RichText>();
			try
			{
				Assembly a = Assembly.LoadFile(fileName);

				int indent = 0;
				// Display information about the EXE assembly.
				Display(result, Col.White, indent, "Assembly identity = {0}", a.FullName);
				Display(result, Col.White, indent + 1, "Codebase = {0}", a.CodeBase);

				// Display the set of assemblies our assemblies reference.
				Display(result, Col.White, indent, string.Empty);
				Display(result, Col.Red, indent, "Referenced assemblies:");
				foreach (AssemblyName an in a.GetReferencedAssemblies())
				{
					DisplayAssemblyName(result, indent, an);
				}

				// Display information about each assembly loading into this AppDomain.
				Display(result, Col.White, indent, string.Empty);
				Display(result, Col.Red, indent, "Loaded assemblies:");
				foreach (Assembly b in AppDomain.CurrentDomain.GetAssemblies())
				{
					var an = b.GetName();
					DisplayAssemblyName(result, indent, an);
					//Display(result, Col.White, indent, "Assembly: {0}", b);

					//if (SkipSystem(b))
					//{
					//	continue;
					//}

					//// Display information about each module of this assembly.
					//foreach (Module m in b.GetModules(true))
					//{
					//	Display(result, Col.Green, indent + 1, "Module: {0}", m.Name);
					//}

					//// Display information about each type exported from this assembly.
					//indent += 1;
					//foreach (Type t in b.GetExportedTypes())
					//{
					//	Display(result, Col.Blue, 0, string.Empty);
					//	Display(result, Col.Blue, indent, "Type: {0}", t);

					//	// For each type, show its members & their custom attributes.
					//	indent += 1;
					//	foreach (MemberInfo mi in t.GetMembers())
					//	{
					//		Display(result, Col.Blue, indent, "Member: {0}", mi.Name);
					//		DisplayAttributes(result, Col.Gray, indent, mi);

					//		// If the member is a method, display information about its parameters.
					//		if (mi.MemberType == MemberTypes.Method)
					//		{
					//			foreach (ParameterInfo pi in ((MethodInfo)mi).GetParameters())
					//			{
					//				Display(result, Col.Blue, indent + 1, "Parameter: Type={0}, Name={1}", pi.ParameterType, pi.Name);
					//			}
					//		}

					//		// If the member is a property, display information about the property's accessor methods.
					//		if (mi.MemberType == MemberTypes.Property)
					//		{
					//			foreach (MethodInfo am in ((PropertyInfo)mi).GetAccessors())
					//			{
					//				Display(result, Col.Blue, indent + 1, "Accessor method: {0}", am);
					//			}
					//		}
					//	}
					//	indent -= 1;
					//}
					//indent -= 1;
				}
			}
			catch (Exception ex)
			{
				Console.WriteLine(ex.ToString());
			}

			return result;
		}

		private static void DisplayAssemblyName(IList<RichText> result, int indent, AssemblyName an)
		{
			Display(result, Col.White, indent + 1, an.Name);
			Display(result, Col.Green, indent + 2, "Version = {0}", an.Version);
			Display(result, Col.Green, indent + 2, "Processor = {0}", an.ProcessorArchitecture.ToString());
			Display(result, Col.Green, indent + 2, "PublicKey token = {0}", (BitConverter.ToString(an.GetPublicKeyToken())));
		}

		//// Displays the custom attributes applied to the specified member.
		//public static void DisplayAttributes(IList<RichText> result, Col c, int indent, MemberInfo mi)
		//{
		//	// Get the set of custom attributes; if none exist, just return.
		//	object[] attrs = mi.GetCustomAttributes(false);
		//	if (attrs.Length == 0) { return; }

		//	// Display the custom attributes applied to this member.
		//	Display(result, c, indent + 1, "Attributes:");
		//	foreach (object o in attrs)
		//	{
		//		Display(result, c, indent + 2, "{0}", o.ToString(), c);
		//	}
		//}

		// Display a formatted string indented by the specified amount.
		private static void Display(IList<RichText> result, Col c, int indent, string format, params object[] param)
		{
			if (result.Count < 999)
			{
				result.Add(new RichText(new string(' ', indent * 2), Col.White));
				result.Add(new RichText(string.Format(format, param) + Environment.NewLine, c));
			}
		}

		//private static bool SkipSystem(Assembly b)
		//{
		//	string name = b.GetName().Name;
		//	string scope = b.GetType().Module.ScopeName;

		//	if (name == "mscorlib")
		//		return true;
		//	if (name.StartsWith("System"))
		//		return true;
		//	if (name.StartsWith("Microsoft"))
		//		return true;
		//	if (name.StartsWith("Windows"))
		//		return true;
		//	if (name.StartsWith("Presentation"))
		//		return true;

		//	return false;
		//}
	}
}
