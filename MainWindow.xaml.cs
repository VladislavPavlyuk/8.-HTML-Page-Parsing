using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using HtmlAgilityPack;

namespace HtmlParserApp
{
    public partial class MainWindow : Window
    {
        private readonly HttpClient _httpClient;

        public MainWindow()
        {
            InitializeComponent();
            _httpClient = new HttpClient();
            _httpClient.Timeout = TimeSpan.FromSeconds(30);
        }

        private async void LoadButton_Click(object sender, RoutedEventArgs e)
        {
            string url = UrlTextBox.Text.Trim();
            
            if (string.IsNullOrEmpty(url))
            {
                StatusTextBlock.Text = "Please enter a URL";
                return;
            }

            // Add protocol if missing
            if (!url.StartsWith("http://") && !url.StartsWith("https://"))
            {
                url = "https://" + url;
                UrlTextBox.Text = url;
            }

            try
            {
                LoadButton.IsEnabled = false;
                StatusTextBlock.Text = "Loading HTML...";
                HtmlTextBox.Text = "";
                LinksListBox.Items.Clear();

                // Load HTML asynchronously
                string htmlContent = await LoadHtmlAsync(url);
                
                HtmlTextBox.Text = htmlContent;
                StatusTextBlock.Text = $"HTML loaded successfully ({htmlContent.Length} characters)";

                // Parse HTML and extract hyperlinks
                List<string> links = ExtractHyperlinks(htmlContent, url);
                
                foreach (string link in links)
                {
                    LinksListBox.Items.Add(link);
                }

                StatusTextBlock.Text = $"Found {links.Count} hyperlink(s)";
            }
            catch (Exception ex)
            {
                StatusTextBlock.Text = $"Error: {ex.Message}";
                MessageBox.Show($"Failed to load HTML: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                LoadButton.IsEnabled = true;
            }
        }

        private async Task<string> LoadHtmlAsync(string url)
        {
            try
            {
                HttpResponseMessage response = await _httpClient.GetAsync(url);
                response.EnsureSuccessStatusCode();
                
                byte[] contentBytes = await response.Content.ReadAsByteArrayAsync();
                string htmlContent = Encoding.UTF8.GetString(contentBytes);
                
                return htmlContent;
            }
            catch (HttpRequestException ex)
            {
                throw new Exception($"HTTP request failed: {ex.Message}", ex);
            }
            catch (TaskCanceledException ex)
            {
                throw new Exception("Request timeout", ex);
            }
        }

        private List<string> ExtractHyperlinks(string htmlContent, string baseUrl)
        {
            List<string> links = new List<string>();
            
            try
            {
                HtmlDocument doc = new HtmlDocument();
                doc.LoadHtml(htmlContent);

                // Find all <a> tags
                HtmlNodeCollection anchorNodes = doc.DocumentNode.SelectNodes("//a[@href]");
                
                if (anchorNodes != null)
                {
                    foreach (HtmlNode node in anchorNodes)
                    {
                        string href = node.GetAttributeValue("href", "");
                        
                        if (!string.IsNullOrEmpty(href))
                        {
                            // Convert relative URLs to absolute URLs
                            string absoluteUrl = ConvertToAbsoluteUrl(href, baseUrl);
                            
                            // Avoid duplicates
                            if (!links.Contains(absoluteUrl))
                            {
                                links.Add(absoluteUrl);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error parsing HTML: {ex.Message}", "Parsing Error", MessageBoxButton.OK, MessageBoxImage.Warning);
            }

            return links;
        }

        private string ConvertToAbsoluteUrl(string href, string baseUrl)
        {
            // If href is already absolute, return it
            if (href.StartsWith("http://") || href.StartsWith("https://"))
            {
                return href;
            }

            // If href starts with //, add protocol
            if (href.StartsWith("//"))
            {
                Uri baseUri = new Uri(baseUrl);
                return baseUri.Scheme + ":" + href;
            }

            // If href starts with /, it's an absolute path
            if (href.StartsWith("/"))
            {
                Uri baseUri = new Uri(baseUrl);
                return $"{baseUri.Scheme}://{baseUri.Host}{href}";
            }

            // Otherwise, it's a relative URL
            try
            {
                Uri baseUri = new Uri(baseUrl);
                Uri relativeUri = new Uri(baseUri, href);
                return relativeUri.AbsoluteUri;
            }
            catch
            {
                // If URI parsing fails, return original href
                return href;
            }
        }

        private void LinksListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (LinksListBox.SelectedItem != null)
            {
                string selectedLink = LinksListBox.SelectedItem.ToString();
                Clipboard.SetText(selectedLink);
                StatusTextBlock.Text = $"Copied to clipboard: {selectedLink}";
            }
        }

        protected override void OnClosed(EventArgs e)
        {
            _httpClient?.Dispose();
            base.OnClosed(e);
        }
    }
}

