using System.ComponentModel;

namespace Orthogonal.Common.Basic
{
	/// <summary>
	/// An interface with a single event implemented by the <see cref="SafeObservableCollection{T}"/>
	/// that tells listeners that some item in the collection has a property value changed.
	/// </summary>
	/// <remarks>
	/// This interface was created to help clients using reflection to discover that a property
	/// (typically a safe collection) implements this interface and let them more easily add and
	/// remove handlers.
	/// </remarks>
	public interface INotifyItemPropertyChanged
	{
		/// <summary>
		/// The event is raised when the property value of an item in a <see cref="SafeObservableCollection{T}"/> changes.
		/// </summary>
		event PropertyChangedEventHandler ItemPropertyChanged;
	}
}
