using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace UnityConsole
{
    /// <summary>
    /// Descobre os comandos em runtime por reflection (substitui o source generator / ConsoleGenerator.dll).
    /// Procura classes com [ConsoleContainer] e métodos com [ConsoleCommand] e devolve a mesma
    /// estrutura (SourceGeneratedCommand) que o ConsoleCommandManager já usa.
    /// </summary>
    public static class ConsoleCommandScanner
    {
        private const BindingFlags MethodFlags =
            BindingFlags.Public |
            BindingFlags.NonPublic |
            BindingFlags.Instance |
            BindingFlags.Static |
            BindingFlags.DeclaredOnly;

        public static List<SourceGeneratedCommand> Scan(bool logSummary = true)
        {
            var commands = new List<SourceGeneratedCommand>();
            var usedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            Assembly attributeAssembly = typeof(ConsoleCommandAttribute).Assembly;
            string attributeAssemblyName = attributeAssembly.GetName().Name;

            foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                if (!CanContainCommands(assembly, attributeAssembly, attributeAssemblyName))
                    continue;

                foreach (Type type in GetTypesSafe(assembly))
                    ScanType(type, commands, usedNames);
            }

            if (logSummary)
            {
                string names = string.Join(", ", commands.Select(c => c.CommandName).OrderBy(n => n));
                Debug.Log($"[Console] {commands.Count} command(s) registered via reflection: {names}");
            }

            return commands;
        }

        // Só vale olhar assemblies que conseguem usar o atributo: o próprio ou os que o referenciam.
        // Evita varrer centenas de tipos de System.*, UnityEngine.* etc.
        private static bool CanContainCommands(Assembly assembly, Assembly attributeAssembly, string attributeAssemblyName)
        {
            if (assembly.IsDynamic)
                return false;

            if (assembly == attributeAssembly)
                return true;

            try
            {
                return assembly.GetReferencedAssemblies().Any(a => a.Name == attributeAssemblyName);
            }
            catch
            {
                return false;
            }
        }

        private static IEnumerable<Type> GetTypesSafe(Assembly assembly)
        {
            try
            {
                return assembly.GetTypes();
            }
            catch (ReflectionTypeLoadException exception)
            {
                return exception.Types.Where(t => t != null);
            }
            catch
            {
                return Enumerable.Empty<Type>();
            }
        }

        private static void ScanType(Type type, List<SourceGeneratedCommand> commands, HashSet<string> usedNames)
        {
            if (type.ContainsGenericParameters)
                return;

            ConsoleContainerAttribute container = type.GetCustomAttribute<ConsoleContainerAttribute>(false);

            foreach (MethodInfo method in type.GetMethods(MethodFlags))
            {
                ConsoleCommandAttribute attribute = method.GetCustomAttribute<ConsoleCommandAttribute>(false);

                if (attribute == null)
                    continue;

                if (!IsValid(type, method))
                    continue;

                string commandName = BuildCommandName(container, method, attribute);

                if (!usedNames.Add(commandName))
                {
                    Debug.LogWarning($"[Console] Duplicate command '{commandName}' ({type.Name}.{method.Name}) ignored.");
                    continue;
                }

                Type[] parameterTypes = method.GetParameters().Select(p => p.ParameterType).ToArray();

                commands.Add(new SourceGeneratedCommand(
                    commandName: commandName,
                    description: attribute.Description,
                    hexColor: attribute.HexColor,
                    isStatic: method.IsStatic,
                    classType: type,
                    methodName: method.Name,
                    parameterTypes: parameterTypes
                ));
            }
        }

        private static bool IsValid(Type type, MethodInfo method)
        {
            if (method.ContainsGenericParameters)
            {
                Debug.LogWarning($"[Console] {type.Name}.{method.Name}: generic methods cannot be commands.");
                return false;
            }

            if (method.GetParameters().Any(p => p.ParameterType.IsByRef))
            {
                Debug.LogWarning($"[Console] {type.Name}.{method.Name}: ref/out parameters are not supported.");
                return false;
            }

            // O manager localiza a instância com FindFirstObjectByType, então só funciona para componentes.
            if (!method.IsStatic && !typeof(UnityEngine.Object).IsAssignableFrom(type))
            {
                Debug.LogWarning($"[Console] {type.Name}.{method.Name}: instance commands must be on a UnityEngine.Object (or be static).");
                return false;
            }

            return true;
        }

        // Regra: "<prefixo do container>.<nome>" (ex.: steam.join_lobby, console.clear).
        // Sem container, só o nome. Sem nome no atributo, usa o nome do método.
        // Se o seu gerador antigo usava outra convenção, ajuste aqui.
        private static string BuildCommandName(ConsoleContainerAttribute container, MethodInfo method, ConsoleCommandAttribute attribute)
        {
            string name = string.IsNullOrWhiteSpace(attribute.Name) ? method.Name : attribute.Name;

            string fullName = container != null && !string.IsNullOrWhiteSpace(container.Prefix)
                ? $"{container.Prefix}.{name}"
                : name;

            return fullName.Trim().ToLowerInvariant();
        }
    }
}