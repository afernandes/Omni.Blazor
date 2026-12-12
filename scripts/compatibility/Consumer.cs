using Omni.Blazor.Components;

var button = new OmniButton { Text = "contract" };
var chat = new OmniChatMessage { Timestamp = new DateTime(2026, 1, 1) };
var grid = new OmniDataGrid<string> { PersistKey = "view" };
if (button.Text != "contract" || chat.Timestamp.Day != 1 || grid.PersistKey != "view")
    throw new InvalidOperationException("The previous consumer observed an unexpected result.");
Console.WriteLine(typeof(OmniButton).Assembly.ManifestModule.ModuleVersionId);
