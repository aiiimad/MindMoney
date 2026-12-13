using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;
using MindMoney.Application.ViewModels;

namespace MindMoney.Desktop.Views;

public partial class AssistantView : UserControl
{
    private AssistantViewModel? _viewModel;

    public AssistantView()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
        => Attach();

    private void OnUnloaded(object sender, RoutedEventArgs e)
        => Detach();

    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
        => Attach();

    private void Attach()
    {
        Detach();
        if (DataContext is not AssistantViewModel viewModel)
        {
            return;
        }

        _viewModel = viewModel;
        viewModel.Messages.CollectionChanged += OnMessagesChanged;
        ScrollToEnd();
    }

    private void Detach()
    {
        if (_viewModel is not null)
        {
            _viewModel.Messages.CollectionChanged -= OnMessagesChanged;
            _viewModel = null;
        }
    }

    private void OnMessagesChanged(object? sender, NotifyCollectionChangedEventArgs e)
        => Dispatcher.BeginInvoke(ScrollToEnd);

    private void ScrollToEnd()
    {
        if (_viewModel?.Messages.Count > 0)
        {
            MessagesList.ScrollIntoView(_viewModel.Messages[^1]);
        }
    }
}
