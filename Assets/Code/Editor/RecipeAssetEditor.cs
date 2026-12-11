// using UnityEditor;
// using UnityEngine;

// /// <summary>
// /// Shows the whole recipe as one line at the top of the inspector, plus any validation
// /// problems, above the normal fields. Works for any asset implementing IRecipeDefinition.
// /// Must stay inside an "Editor" folder.
// ///
// /// CustomEditor can't be applied twice to one class, so each recipe type gets a tiny subclass below.
// /// </summary>
// public abstract class RecipeAssetEditor : Editor
// {
//     public override void OnInspectorGUI()
//     {
//         if (target is IRecipeDefinition recipe)
//         {
//             EditorGUILayout.HelpBox(recipe.BuildSummary(), MessageType.None);

//             foreach (string error in recipe.GetValidationErrors())
//             {
//                 EditorGUILayout.HelpBox(error, MessageType.Warning);
//             }

//             EditorGUILayout.Space();
//         }

//         DrawDefaultInspector();
//     }
// }

// [CustomEditor(typeof(RecipeSO))]
// public sealed class RecipeSOEditor : RecipeAssetEditor { }

// [CustomEditor(typeof(JarRecipeSO))]
// public sealed class JarRecipeSOEditor : RecipeAssetEditor { }