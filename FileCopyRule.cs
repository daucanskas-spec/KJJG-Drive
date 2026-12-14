namespace MiestasDrive;

public sealed class FileCopyRule
{
	public string Key { get; set; }

	public string Source { get; set; }

	public bool Folder { get; set; }

	public override string ToString()
	{
		return Source;
	}
}

