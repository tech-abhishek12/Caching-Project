namespace Store.Data;

/// <summary>The request refers to a record that does not exist, such as an unknown category.</summary>
public sealed class InvalidReferenceException(string message, Exception? inner = null) : Exception(message, inner);

/// <summary>The request is valid but clashes with the current data, such as too little stock.</summary>
public sealed class DataConflictException(string message, Exception? inner = null) : Exception(message, inner);
