using UnityEngine;
public interface IValueConverter
{
    object ConvertFromSource(object value, System.Type targetType);

    object ConvertFromTarget(object value, System.Type sourceType);
}
