namespace RedondoMvcapp.Models;

public class ModulePageViewModel
{
    public string Title { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public List<string> Features { get; set; } = [];

    public List<string> Reports { get; set; } = [];
}
