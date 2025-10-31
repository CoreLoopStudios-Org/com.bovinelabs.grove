// <copyright file="MethodDeclarationSyntaxExtension.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.ContextGenerator.Extensions
{
    using System.Linq;
    using System.Text;
    using Microsoft.CodeAnalysis.CSharp.Syntax;

    public static class MethodDeclarationSyntaxExtension
    {
        public static bool HasAttribute(this MethodDeclarationSyntax method, string attribute)
        {
            foreach (AttributeListSyntax attr in method.AttributeLists)
            {
                foreach (var subAttr in attr.Attributes)
                {
                    var name = subAttr.Name.ToString().Split('.').Last();
                    if (!name.EndsWith("Attribute"))
                    {
                        name += "Attribute";
                    }

                    if (name.Equals(attribute))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        public static bool HasAnyAttribute(this MethodDeclarationSyntax method, params string[] attributes)
        {
            if (attributes == null || attributes.Length == 0)
            {
                return false;
            }

            foreach (AttributeListSyntax attr in method.AttributeLists)
            {
                foreach (var subAttr in attr.Attributes)
                {
                    // Remove any namespace
                    var name = subAttr.Name.ToString().Split('.').Last();
                    if (!name.EndsWith("Attribute"))
                    {
                        name += "Attribute";
                    }

                    if(attributes.Any(a => a.Equals(name)))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        public static string GetAnyAttribute(this MethodDeclarationSyntax method, params string[] attributes)
        {
            if (attributes == null || attributes.Length == 0)
            {
                return null;
            }

            foreach (AttributeListSyntax attr in method.AttributeLists)
            {
                foreach (var subAttr in attr.Attributes)
                {
                    // Remove any namespace
                    var name = subAttr.Name.ToString().Split('.').Last();
                    if (!name.EndsWith("Attribute"))
                    {
                        name += "Attribute";
                    }

                    var result = attributes.FirstOrDefault(a => a.Equals(name));

                    if(result != null)
                    {
                        return result;
                    }
                }
            }

            return null;
        }

        public static AttributeSyntax GetAttribute(this MethodDeclarationSyntax method, string attribute)
        {
            foreach (AttributeListSyntax attr in method.AttributeLists)
            {
                foreach (AttributeSyntax subAttr in attr.Attributes)
                {
                    var name = subAttr.Name.ToString().Split('.').Last();
                    if (!name.EndsWith("Attribute"))
                    {
                        name += "Attribute";
                    }

                    if (name.Equals(attribute))
                    {
                        return subAttr;
                    }
                }
            }

            return null;
        }

        public static string GetContainingTypeFullName(this MethodDeclarationSyntax methodDeclaration)
        {
            var containingType = methodDeclaration.GetContainingType();
            if (containingType == null)
            {
                return null;
            }

            var fullName = new StringBuilder();
            BuildFullTypeName(containingType, fullName);
            return fullName.ToString();
        }

        public static bool IsGenericMethod(this MethodDeclarationSyntax methodDeclaration)
        {
            return methodDeclaration.TypeParameterList != null;
        }
        public static bool IsInGenericClass(this MethodDeclarationSyntax methodDeclaration)
        {
            // Traverse the syntax tree upwards to check for containing generic classes
            var containingType = methodDeclaration.GetContainingType();
            while (containingType != null)
            {
                if (containingType.TypeParameterList != null)
                {
                    return true;
                }
                containingType = containingType.GetContainingType();
            }

            return false;
        }

        public static bool IsGenericMethodOrInGenericClass(this MethodDeclarationSyntax methodDeclaration)
        {
            return methodDeclaration.IsGenericMethod() || methodDeclaration.IsInGenericClass();
        }


        private static void BuildFullTypeName(TypeDeclarationSyntax typeDeclaration, StringBuilder fullName)
        {
            if (typeDeclaration.Parent is TypeDeclarationSyntax parentType)
            {
                BuildFullTypeName(parentType, fullName);
                fullName.Append('.');
            }
            fullName.Append(typeDeclaration.Identifier.Text);
        }
    }
}
