using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using PolyModLauncher.Models;
using PolyModLauncher.Services;
using Avalonia.Controls.Primitives;

namespace PolyModLauncher.Views;

public partial class MainWindow : Window
{
    private const string APP_NAME = "PolyMod Launcher";
    private const string APP_VERSION = "v1.0.0";

    private List<Category> categories = new();
    private Category selectedCategory;
    private Control mainContentArea;
    private ApiClient apiClient = new();

    // Modern color palette
    private readonly Color primaryDark = Color.Parse("#0f1419");
    private readonly Color cardBackground = Color.Parse("#1a1f2e");
    private readonly Color accentBlue = Color.Parse("#6366f1");
    private readonly Color accentPurple = Color.Parse("#a855f7");
    private readonly Color textPrimary = Colors.White;
    private readonly Color textSecondary = Color.Parse("#9ca3af");

    public MainWindow()
    {
        InitializeComponent();
        Title = APP_NAME;
        Width = 1400;
        Height = 800;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Background = new SolidColorBrush(primaryDark);

        // Define categories with gradients
        categories = new List<Category>
        {
            new Category("home", "🏠 Home", "#1f4c7f", false),
            new Category("mods", "🧩 Mods", "#5c2d7f", true, "mods"),
            new Category("account", "👤 Account", "#2d5c3f", false),
            new Category("settings", "⚙️ Settings", "#5c4c2d", false)
        };

        selectedCategory = categories.First();

        // Create main layout
        var mainGrid = new Grid
        {
            RowDefinitions = new("Auto,*,Auto"),
            ColumnDefinitions = new("280,*"),
            Background = new SolidColorBrush(primaryDark)
        };

        // Header with gradient
        var header = CreateModernHeader();
        mainGrid.Children.Add(header);
        Grid.SetRow(header, 0);
        Grid.SetColumn(header, 0);
        Grid.SetColumnSpan(header, 2);

        // Sidebar
        var sidebar = CreateModernSidebar();
        mainGrid.Children.Add(sidebar);
        Grid.SetRow(sidebar, 1);
        Grid.SetColumn(sidebar, 0);

        // Main content
        mainContentArea = CreateModernContent(selectedCategory);
        mainGrid.Children.Add(mainContentArea);
        Grid.SetRow(mainContentArea, 1);
        Grid.SetColumn(mainContentArea, 1);

        // Footer
        var footer = CreateModernFooter();
        mainGrid.Children.Add(footer);
        Grid.SetRow(footer, 2);
        Grid.SetColumn(footer, 0);
        Grid.SetColumnSpan(footer, 2);

        Content = mainGrid;
    }

    private Control CreateModernHeader()
    {
        var headerBorder = new Border
        {
            Background = new LinearGradientBrush
            {
                StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
                EndPoint = new RelativePoint(1, 0, RelativeUnit.Relative),
                GradientStops = new GradientStops
                {
                    new GradientStop(Color.Parse("#1f2937"), 0),
                    new GradientStop(Color.Parse("#111827"), 1)
                }
            },
            Padding = new(24, 16),
            BorderThickness = new(0, 0, 0, 1),
            BorderBrush = new SolidColorBrush(Color.Parse("#374151"))
        };

        var header = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 12,
            VerticalAlignment = VerticalAlignment.Center
        };

        // Icon
        var icon = new Border
        {
            Width = 40,
            Height = 40,
            CornerRadius = new(8),
            Background = new LinearGradientBrush
            {
                StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
                EndPoint = new RelativePoint(1, 1, RelativeUnit.Relative),
                GradientStops = new GradientStops
                {
                    new GradientStop(accentBlue, 0),
                    new GradientStop(accentPurple, 1)
                }
            },
            Child = new TextBlock
            {
                Text = "⚡",
                FontSize = 24,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            }
        };

        var titleSection = new StackPanel { Spacing = 2 };
        titleSection.Children.Add(new TextBlock
        {
            Text = APP_NAME,
            FontSize = 20,
            FontWeight = FontWeight.Bold,
            Foreground = new SolidColorBrush(textPrimary)
        });

        titleSection.Children.Add(new TextBlock
        {
            Text = APP_VERSION,
            FontSize = 12,
            Foreground = new SolidColorBrush(textSecondary)
        });

        header.Children.Add(icon);
        header.Children.Add(titleSection);

        headerBorder.Child = header;
        return headerBorder;
    }

    private Control CreateModernSidebar()
    {
        var sidebarBorder = new Border
        {
            Background = new SolidColorBrush(Color.Parse("#111827")),
            BorderThickness = new(0, 0, 1, 0),
            BorderBrush = new SolidColorBrush(Color.Parse("#374151"))
        };

        var scrollViewer = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };

        var sidebar = new StackPanel { Spacing = 0 };

        // Profile section
        sidebar.Children.Add(CreateModernProfileCard());

        // Category buttons
        sidebar.Children.Add(new Border { Height = 1, Background = new SolidColorBrush(Color.Parse("#374151")), Margin = new(0, 12) });

        foreach (var category in categories)
        {
            sidebar.Children.Add(CreateModernCategoryButton(category));
        }

        // Spacer
        sidebar.Children.Add(new Border { Height = 1 });

        // Padding wrapper
        var wrapper = new Border
        {
            Child = sidebar,
            Padding = new(12),
            Background = new SolidColorBrush(Color.Parse("#111827"))
        };

        scrollViewer.Content = wrapper;
        sidebarBorder.Child = scrollViewer;
        return sidebarBorder;
    }

    private Control CreateModernProfileCard()
    {
        var card = new Border
        {
            Background = new LinearGradientBrush
            {
                StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
                EndPoint = new RelativePoint(1, 1, RelativeUnit.Relative),
                GradientStops = new GradientStops
                {
                    new GradientStop(Color.Parse("#1f3a5f"), 0),
                    new GradientStop(Color.Parse("#2d2a5f"), 1)
                }
            },
            CornerRadius = new(12),
            Padding = new(16),
            Margin = new(0, 8)
        };

        var content = new StackPanel { Spacing = 12 };

        // Avatar
        var avatar = new Border
        {
            Width = 56,
            Height = 56,
            CornerRadius = new(8),
            Background = new LinearGradientBrush
            {
                StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
                EndPoint = new RelativePoint(1, 1, RelativeUnit.Relative),
                GradientStops = new GradientStops
                {
                    new GradientStop(Color.Parse("#60a5fa"), 0),
                    new GradientStop(Color.Parse("#8b5cf6"), 1)
                }
            },
            Child = new TextBlock
            {
                Text = "👤",
                FontSize = 28,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            }
        };

        var profileInfo = new StackPanel { Spacing = 4 };
        profileInfo.Children.Add(new TextBlock
        {
            Text = "Guest User",
            FontSize = 14,
            FontWeight = FontWeight.Bold,
            Foreground = new SolidColorBrush(textPrimary)
        });

        profileInfo.Children.Add(new TextBlock
        {
            Text = "Not logged in",
            FontSize = 11,
            Foreground = new SolidColorBrush(textSecondary)
        });

        content.Children.Add(avatar);
        content.Children.Add(profileInfo);

        card.Child = content;
        return card;
    }

    private Button CreateModernCategoryButton(Category category)
    {
        var button = new Button
        {
            Content = category.DisplayName,
            Background = new SolidColorBrush(Color.Parse("#1f2937")),
            Foreground = new SolidColorBrush(textPrimary),
            Padding = new(12, 10),
            Margin = new(0, 6),
            CornerRadius = new(8),
            HorizontalContentAlignment = HorizontalAlignment.Left,
            FontSize = 14,
            Cursor = new Avalonia.Input.Cursor(Avalonia.Input.StandardCursorType.Hand)
        };

        button.PointerEntered += (s, e) =>
        {
            button.Background = new SolidColorBrush(Color.Parse("#2d3748"));
        };

        button.PointerExited += (s, e) =>
        {
            button.Background = new SolidColorBrush(Color.Parse("#1f2937"));
        };

        button.Click += async (s, e) =>
        {
            selectedCategory = category;
            var parent = (Panel)mainContentArea.Parent;
            parent.Children.Remove(mainContentArea);
            mainContentArea = CreateModernContent(category);
            parent.Children.Add(mainContentArea);
            Grid.SetRow(mainContentArea, 1);
            Grid.SetColumn(mainContentArea, 1);
        };

        return button;
    }

    private Control CreateModernContent(Category category)
    {
        var scrollViewer = new ScrollViewer
        {
            Background = CreateGradientBackground(category)
        };

        var mainPanel = new StackPanel { Spacing = 24 };

        var contentWrapper = new Border
        {
            Child = mainPanel,
            Padding = new(32),
            Background = new SolidColorBrush(primaryDark)
        };

        // Title with icon
        mainPanel.Children.Add(CreateContentHeader(category.DisplayName));

        if (category.FetchFromBackend && category.ApiEndpoint != null)
        {
            var loadingText = new TextBlock
            {
                Text = "⏳ Loading...",
                FontSize = 16,
                Foreground = new SolidColorBrush(textSecondary)
            };
            mainPanel.Children.Add(loadingText);
            _ = FetchAndUpdateModernContent(mainPanel, category, loadingText);
        }
        else
        {
            mainPanel.Children.Add(CreateModernCategoryContent(category));
        }

        scrollViewer.Content = contentWrapper;
        return scrollViewer;
    }

    private Control CreateContentHeader(string title)
    {
        return new TextBlock
        {
            Text = title,
            FontSize = 32,
            FontWeight = FontWeight.Bold,
            Foreground = new SolidColorBrush(textPrimary),
            Margin = new(0, 0, 0, 8)
        };
    }

    private async Task FetchAndUpdateModernContent(StackPanel mainPanel, Category category, TextBlock loadingText)
    {
        var data = await apiClient.GetFromEndpointAsync(category.ApiEndpoint!);
        mainPanel.Children.Remove(loadingText);
        mainPanel.Children.Add(CreateModDataCard(data));
    }

    private Control CreateModDataCard(string data)
    {
        var card = new Border
        {
            Background = new LinearGradientBrush
            {
                StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
                EndPoint = new RelativePoint(1, 1, RelativeUnit.Relative),
                GradientStops = new GradientStops
                {
                    new GradientStop(Color.Parse("#1f2937"), 0),
                    new GradientStop(Color.Parse("#111827"), 1)
                }
            },
            CornerRadius = new(16),
            Padding = new(24),
            BorderThickness = new(1),
            BorderBrush = new SolidColorBrush(Color.Parse("#374151"))
        };

        card.Child = new TextBlock
        {
            Text = data,
            FontSize = 13,
            Foreground = new SolidColorBrush(textSecondary),
            TextWrapping = TextWrapping.Wrap,
            FontFamily = "Courier New"
        };

        return card;
    }

    private Control CreateModernCategoryContent(Category category)
    {
        return category.Name switch
        {
            "home" => CreateModernHomeContent(),
            "account" => CreateModernAccountContent(),
            "settings" => CreateModernSettingsContent(),
            _ => new TextBlock { Text = "Unknown category" }
        };
    }

    private Control CreateModernHomeContent()
    {
        var panel = new StackPanel { Spacing = 20 };

        // Welcome card
        var welcomeCard = new Border
        {
            Background = new LinearGradientBrush
            {
                StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
                EndPoint = new RelativePoint(1, 1, RelativeUnit.Relative),
                GradientStops = new GradientStops
                {
                    new GradientStop(Color.Parse("#1e3a8a"), 0),
                    new GradientStop(Color.Parse("#312e81"), 1)
                }
            },
            CornerRadius = new(16),
            Padding = new(32),
            BorderThickness = new(1),
            BorderBrush = new SolidColorBrush(Color.Parse("#3b82f6"))
        };

        var welcomeContent = new StackPanel { Spacing = 12 };
        welcomeContent.Children.Add(new TextBlock
        {
            Text = "Welcome to PolyMod! 🎮",
            FontSize = 20,
            FontWeight = FontWeight.Bold,
            Foreground = new SolidColorBrush(textPrimary)
        });

        welcomeContent.Children.Add(new TextBlock
        {
            Text = "Discover and manage amazing mods for your favorite games. Browse the Mods section to get started.",
            FontSize = 14,
            Foreground = new SolidColorBrush(textSecondary),
            TextWrapping = TextWrapping.Wrap
        });

        welcomeCard.Child = welcomeContent;
        panel.Children.Add(welcomeCard);

        // Quick actions
        panel.Children.Add(new TextBlock
        {
            Text = "Quick Actions",
            FontSize = 18,
            FontWeight = FontWeight.Bold,
            Foreground = new SolidColorBrush(textPrimary),
            Margin = new(0, 12, 0, 0)
        });

        var buttonGrid = new Grid
        {
            ColumnDefinitions = new("*,*"),
            RowDefinitions = new("Auto,Auto"),
            RowSpacing = 12
        };

        var buttons = new[] 
        { 
            ("Browse Mods", "🧩"), 
            ("My Account", "👤"),
            ("Settings", "⚙️"),
            ("Help", "❓")
        };

        int idx = 0;
        foreach (var (text, emoji) in buttons)
        {
            var btn = CreateActionButton(emoji + " " + text);
            buttonGrid.Children.Add(btn);
            Grid.SetRow(btn, idx / 2);
            Grid.SetColumn(btn, idx % 2);
            idx++;
        }

        panel.Children.Add(buttonGrid);

        return panel;
    }

    private Control CreateModernAccountContent()
    {
        var panel = new StackPanel { Spacing = 20 };

        // Status card
        var statusCard = new Border
        {
            Background = new LinearGradientBrush
            {
                StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
                EndPoint = new RelativePoint(1, 1, RelativeUnit.Relative),
                GradientStops = new GradientStops
                {
                    new GradientStop(Color.Parse("#1f3a5f"), 0),
                    new GradientStop(Color.Parse("#2d2a5f"), 1)
                }
            },
            CornerRadius = new(16),
            Padding = new(32),
            BorderThickness = new(1),
            BorderBrush = new SolidColorBrush(Color.Parse("#60a5fa"))
        };

        var statusContent = new StackPanel { Spacing = 12 };
        statusContent.Children.Add(new TextBlock
        {
            Text = "Account Status",
            FontSize = 18,
            FontWeight = FontWeight.Bold,
            Foreground = new SolidColorBrush(textPrimary)
        });

        statusContent.Children.Add(new TextBlock
        {
            Text = "Not Logged In",
            FontSize = 14,
            Foreground = new SolidColorBrush(Color.Parse("#ef4444"))
        });

        statusCard.Child = statusContent;
        panel.Children.Add(statusCard);

        // Login button
        var loginBtn = new Button
        {
            Content = "🔑 Sign In with PolyMod",
            Background = new LinearGradientBrush
            {
                StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
                EndPoint = new RelativePoint(1, 0, RelativeUnit.Relative),
                GradientStops = new GradientStops
                {
                    new GradientStop(accentBlue, 0),
                    new GradientStop(accentPurple, 1)
                }
            },
            Foreground = new SolidColorBrush(textPrimary),
            Padding = new(32, 14),
            FontSize = 14,
            FontWeight = FontWeight.Bold,
            CornerRadius = new(8),
            Margin = new(0, 20)
        };

        panel.Children.Add(loginBtn);

        return panel;
    }

    private Control CreateModernSettingsContent()
    {
        var panel = new StackPanel { Spacing = 20 };

        var settingGroups = new[] 
        { 
            ("Theme", new[] { ("Dark Mode", "✓ Enabled") }),
            ("Game", new[] { ("Auto Update", "✓ Enabled"), ("Launch Fullscreen", "✗ Disabled") }),
            ("Advanced", new[] { ("Cache", "2.4 GB"), ("Data Folder", "/Users/...") })
        };

        foreach (var (groupName, settings) in settingGroups)
        {
            panel.Children.Add(new TextBlock
            {
                Text = groupName,
                FontSize = 16,
                FontWeight = FontWeight.Bold,
                Foreground = new SolidColorBrush(textPrimary),
                Margin = new(0, 12, 0, 8)
            });

            foreach (var (settingName, value) in settings)
            {
                var settingCard = new Border
                {
                    Background = new SolidColorBrush(Color.Parse("#1f2937")),
                    CornerRadius = new(8),
                    Padding = new(16),
                    Margin = new(0, 6),
                    BorderThickness = new(1),
                    BorderBrush = new SolidColorBrush(Color.Parse("#374151"))
                };

                var settingContent = new StackPanel { Spacing = 4 };
                settingContent.Children.Add(new TextBlock
                {
                    Text = settingName,
                    FontSize = 13,
                    Foreground = new SolidColorBrush(textPrimary)
                });

                settingContent.Children.Add(new TextBlock
                {
                    Text = value,
                    FontSize = 12,
                    Foreground = new SolidColorBrush(textSecondary)
                });

                settingCard.Child = settingContent;
                panel.Children.Add(settingCard);
            }
        }

        return panel;
    }

    private Button CreateActionButton(string text)
    {
        var btn = new Button
        {
            Content = text,
            Background = new LinearGradientBrush
            {
                StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
                EndPoint = new RelativePoint(1, 1, RelativeUnit.Relative),
                GradientStops = new GradientStops
                {
                    new GradientStop(Color.Parse("#1f2937"), 0),
                    new GradientStop(Color.Parse("#111827"), 1)
                }
            },
            Foreground = new SolidColorBrush(textPrimary),
            Padding = new(16, 12),
            FontSize = 13,
            FontWeight = FontWeight.SemiBold,
            CornerRadius = new(8),
            BorderThickness = new(1),
            BorderBrush = new SolidColorBrush(Color.Parse("#374151"))
        };

        btn.PointerEntered += (s, e) =>
        {
            btn.Background = new LinearGradientBrush
            {
                StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
                EndPoint = new RelativePoint(1, 1, RelativeUnit.Relative),
                GradientStops = new GradientStops
                {
                    new GradientStop(Color.Parse("#2d3748"), 0),
                    new GradientStop(Color.Parse("#1a202c"), 1)
                }
            };
        };

        btn.PointerExited += (s, e) =>
        {
            btn.Background = new LinearGradientBrush
            {
                StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
                EndPoint = new RelativePoint(1, 1, RelativeUnit.Relative),
                GradientStops = new GradientStops
                {
                    new GradientStop(Color.Parse("#1f2937"), 0),
                    new GradientStop(Color.Parse("#111827"), 1)
                }
            };
        };

        return btn;
    }

    private Control CreateModernFooter()
    {
        var footer = new Border
        {
            Background = new SolidColorBrush(Color.Parse("#111827")),
            BorderThickness = new(0, 1, 0, 0),
            BorderBrush = new SolidColorBrush(Color.Parse("#374151")),
            Padding = new(32, 20)
        };

        var content = new Grid
        {
            ColumnDefinitions = new("*,Auto"),
            RowSpacing = 20
        };

        var status = new StackPanel { Spacing = 6 };
        status.Children.Add(new TextBlock
        {
            Text = "Ready to Play",
            FontSize = 14,
            FontWeight = FontWeight.Bold,
            Foreground = new SolidColorBrush(textPrimary)
        });

        status.Children.Add(new TextBlock
        {
            Text = "No mods selected",
            FontSize = 12,
            Foreground = new SolidColorBrush(textSecondary)
        });

        content.Children.Add(status);
        Grid.SetColumn(status, 0);

        var playBtn = new Button
        {
            Content = "▶ PLAY",
            Background = new LinearGradientBrush
            {
                StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
                EndPoint = new RelativePoint(1, 0, RelativeUnit.Relative),
                GradientStops = new GradientStops
                {
                    new GradientStop(Color.Parse("#10b981"), 0),
                    new GradientStop(Color.Parse("#059669"), 1)
                }
            },
            Foreground = new SolidColorBrush(textPrimary),
            Padding = new(40, 12),
            FontSize = 14,
            FontWeight = FontWeight.Bold,
            CornerRadius = new(8),
            Width = 140
        };

        content.Children.Add(playBtn);
        Grid.SetColumn(playBtn, 1);

        footer.Child = content;
        return footer;
    }

    private Brush CreateGradientBackground(Category category)
    {
        return new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
            EndPoint = new RelativePoint(1, 1, RelativeUnit.Relative),
            GradientStops = new GradientStops
            {
                new GradientStop(Color.Parse(category.Name switch
                {
                    "home" => "#0f1c3f",
                    "mods" => "#1f0f3f",
                    "account" => "#0f2f1f",
                    "settings" => "#2f1f0f",
                    _ => "#0f1419"
                }), 0),
                new GradientStop(Color.Parse("#0f1419"), 1)
            }
        };
    }
}