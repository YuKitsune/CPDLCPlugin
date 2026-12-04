using CPDLC.Messages;

namespace CPDLCServer.Cpdlc.Uplinks;

// Checks the elements of an uplink from a controller before the uplink is made.
// The aircraft cannot read an uplink with elements that are not valid, so the uplink is not made and not sent.
public static class UplinkElementsValidator
{
    // A FANS 1/A message has 5 elements or less
    public const int MaxElements = 5;

    public static void Validate(IReadOnlyList<UplinkMessageElement>? elements)
    {
        if (elements is null || elements.Count == 0)
            throw new ArgumentException("The uplink has no elements", nameof(elements));

        if (elements.Count > MaxElements)
            throw new ArgumentException($"The uplink has {elements.Count} elements. The maximum is {MaxElements}.", nameof(elements));

        foreach (var element in elements)
        {
            if (element is null)
                throw new ArgumentException("The uplink has an element that is null", nameof(elements));

            var definition = UplinkElements.Find(element.Id);
            if (definition is null)
                throw new ArgumentException($"UM{element.Id} is not a FANS 1/A uplink message element", nameof(elements));

            if (element.Parameters is null || element.Parameters.Count != definition.Parameters.Count)
            {
                throw new ArgumentException(
                    $"UM{element.Id} has {definition.Parameters.Count} parameters, but {element.Parameters?.Count ?? 0} values were given",
                    nameof(elements));
            }

            for (var i = 0; i < element.Parameters.Count; i++)
            {
                if (string.IsNullOrWhiteSpace(element.Parameters[i]))
                {
                    throw new ArgumentException(
                        $"UM{element.Id} has no value for the parameter {definition.Parameters[i].Name}",
                        nameof(elements));
                }
            }
        }
    }
}
