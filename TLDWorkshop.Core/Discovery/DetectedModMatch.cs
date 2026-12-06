namespace TLDWorkshop.Core.Discovery;

// How a mod found in the Mods folder compares with the workshop mod it was matched to.
public enum DetectedModMatch
{
	// Nothing in the workshop could be matched to it.
	NotInWorkshop,

	// Every file the workshop's current package installs is there, byte for byte.
	Identical,

	// The workshop mod was found, and what is in the folder is not its current package. It could be older, newer or edited.
	Different,
}
