using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Configuration;
using System.Diagnostics;
using System.IO;
using System.Security.Cryptography.Xml;
using System.Security.Permissions;
using System.Windows.Controls;
using System.Windows.Input;
using System.Xml.Linq;
using WorkItem_Template_Editor.Model;
using Control = WorkItem_Template_Editor.Model.Control;
using Page = WorkItem_Template_Editor.Model.Page;

namespace WorkItem_Template_Editor.ViewModels
{
    public class FieldViewModel : INotifyPropertyChanged
    {
        private string dummyField = "<FIELD name=\"DummyField\" refname=\"Dummy.RefName\" type=\"String\" reportable=\"dimension\" searchable=\"true\" ></FIELD>";
        private string dummyControl = "<Control FieldName=\"Dummy.RefName\" Type=\"String\" Label=\"Dummy Field\" />";

        private bool _isLoading;
        public bool IsLoading
        {
            get { return _isLoading; }
            set
            {
                _isLoading = value;
                OnPropertyChanged(nameof(IsLoading));
            }
        }

        private ObservableCollection<CheckableItem> _projectList = new ObservableCollection<CheckableItem>();
        public ObservableCollection<CheckableItem> ProjectList
        {
            get { return _projectList; }
            set
            {
                _projectList = value;
                OnPropertyChanged(nameof(ProjectList));
                OnPropertyChanged(nameof(TotalProjectsSelected));
            }
        }

        private ObservableCollection<CheckableItem> _templateList = new ObservableCollection<CheckableItem>();
        public ObservableCollection<CheckableItem> TemplateList
        {
            get { return _templateList; }
            set
            {
                _templateList = value;
                OnPropertyChanged(nameof(TemplateList));
                OnPropertyChanged(nameof(TotalTemplatesSelected));
            }
        }

        private int _totalProjectsSelected = 0;
        public int TotalProjectsSelected
        {
            get { return _totalProjectsSelected; }
            set
            {
                _totalProjectsSelected = value;
                OnPropertyChanged(nameof(TotalProjectsSelected));
            }
        }

        private int _totalTemplatesSelected = 0;
        public int TotalTemplatesSelected
        {
            get { return _totalTemplatesSelected; }
            set
            {
                _totalTemplatesSelected = value;
                OnPropertyChanged(nameof(TotalTemplatesSelected));
            }
        }

        private List<string> _environments;
        public List<string> Environments
        {
            get { return _environments; }
            set
            {
                _environments = value;
                OnPropertyChanged(nameof(Environments));
            }
        }

        private string _selectedEnvironment;
        public string SelectedEnvironment
        {
            get { return _selectedEnvironment; }
            set
            {
                var trimmed = value?.Trim();
                if (_selectedEnvironment != trimmed)
                {
                    _selectedEnvironment = trimmed;
                    FetchEnvironmentUrl();
                    OnPropertyChanged(nameof(SelectedEnvironment));
                }

            }
        }

        private string _environmentUrl;
        public string EnvironmentUrl
        {
            get { return _environmentUrl; }
            set
            {
                if (_environmentUrl != value)
                {
                    _environmentUrl = value;
                    OnPropertyChanged(nameof(EnvironmentUrl));
                }
            }
        }

        private List<string?> _availableTemplates;
        public List<string?> AvailableTemplates
        {
            get { return _availableTemplates; }
            set
            {
                _availableTemplates = value;
                OnPropertyChanged(nameof(AvailableTemplates));
            }
        }

        private string? _selectedTemplate;
        public string? SelectedTemplate
        {
            get { return _selectedTemplate; }
            set
            {
                if (_selectedTemplate != value)
                {
                    _selectedTemplate = value;

                    XDoc = XDocument.Load($"{Path.Combine(ConfigurationManager.AppSettings["TemplatesLocation"], _selectedTemplate)}.xml");
                    OnPropertyChanged(nameof(SelectedTemplate));
                    OnPropertyChanged(nameof(XDoc));
                }
            }
        }

        private ObservableCollection<string> _states;
        public ObservableCollection<string> States
        {
            get { return _states; }
            set
            {
                _states = value;
                OnPropertyChanged(nameof(States));
            }
        }

        private string _selectedState;
        public string SelectedState
        {
            get { return _selectedState; }
            set
            {
                if (_selectedState != value)
                {
                    _selectedState = value;
                    OnPropertyChanged(nameof(SelectedState));
                    OnPropertyChanged(nameof(SelectedStateInnerXML));
                }
            }
        }

        private string _selectedStateInnerXML;
        public string SelectedStateInnerXML
        {
            get
            {
                if (_selectedState != null && string.IsNullOrEmpty(_selectedStateInnerXML))
                {
                    var stateNode = XDoc.Descendants("STATE").FirstOrDefault(x => x.Attribute("value")?.Value == _selectedState);
                    if (stateNode != null)
                    {
                        return stateNode.ToString();
                    }
                }
                return _selectedStateInnerXML;
            }
            set
            {
                if (_selectedStateInnerXML != value)
                {
                    if (!string.IsNullOrEmpty(value))
                    {
                        XDoc.Descendants("STATE").FirstOrDefault(x => x.Attribute("value")?.Value == _selectedState).ReplaceWith(XElement.Parse(value));
                    }
                    _selectedStateInnerXML = value;
                    UpdateStatesDetails();
                    SelectedState = States.FirstOrDefault(x => x == XElement.Parse(value).Attribute("value").Value);
                    OnPropertyChanged(nameof(States));
                    OnPropertyChanged(nameof(SelectedStateInnerXML));
                }
            }
        }

        private ObservableCollection<string> _transitions;
        public ObservableCollection<string> Transitions
        {
            get { return _transitions; }
            set
            {
                _transitions = value;
                OnPropertyChanged(nameof(Transitions));
            }
        }

        private string _selectedTransition;
        public string SelectedTransition
        {
            get { return _selectedTransition; }
            set
            {
                if (_selectedTransition != value)
                {
                    _selectedTransition = value;
                    _selectedTransitionInnerXML = string.Empty; // Reset the inner XML when the transition changes
                    OnPropertyChanged(nameof(SelectedTransition));
                    OnPropertyChanged(nameof(SelectedTransitionInnerXML));
                }
            }
        }

        private string _selectedTransitionInnerXML;
        public string SelectedTransitionInnerXML
        {
            get
            {
                if (_selectedTransition != null && string.IsNullOrEmpty(_selectedTransitionInnerXML))
                {
                    var fromSelectedTransition = _selectedTransition.Split(' ')[0].Split(':')[1].Trim();
                    var toSelectedTransition = _selectedTransition.Split(' ')[1].Split(':')[1].Trim();
                    var transitionNode = XDoc.Descendants("TRANSITION").FirstOrDefault(x => x.Attribute("from")?.Value == fromSelectedTransition && x.Attribute("to")?.Value == toSelectedTransition);
                    if (transitionNode != null)
                    {
                        return transitionNode.ToString();
                    }
                }
                return _selectedTransitionInnerXML; ;
            }
            set
            {
                if (_selectedTransitionInnerXML != value)
                {
                    if (!string.IsNullOrEmpty(value))
                    {
                        var fromSelectedTransition = _selectedTransition.Split(' ')[0].Split(':')[1].Trim();
                        var toSelectedTransition = _selectedTransition.Split(' ')[1].Split(':')[1].Trim();
                        var transitionNode = XDoc.Descendants("TRANSITION").FirstOrDefault(x => x.Attribute("from")?.Value == fromSelectedTransition && x.Attribute("to")?.Value == toSelectedTransition);
                        transitionNode.ReplaceWith(XElement.Parse(value));
                    }
                    _selectedTransitionInnerXML = value;
                    UpdateTransitionsDetails();
                    SelectedTransition = Transitions.FirstOrDefault(x => x == $"from:{XElement.Parse(value).Attribute("from").Value} to:{XElement.Parse(value).Attribute("to").Value}");
                    OnPropertyChanged(nameof(Transitions));
                    OnPropertyChanged(nameof(SelectedTransitionInnerXML));
                }
            }
        }
        private XDocument _xDoc;
        public XDocument XDoc
        {
            get => _xDoc;
            set
            {
                if (_xDoc != value)
                {
                    _xDoc = value;
                    UpdateFieldDetails();
                    UpdateStatesDetails();
                    UpdateTransitionsDetails();
                    OnPropertyChanged(nameof(XDoc));
                    OnPropertyChanged(nameof(FilteredFields));
                    OnPropertyChanged(nameof(States));
                    OnPropertyChanged(nameof(Transitions));
                }
            }
        }

        private XNamespace _ns;
        public XNamespace Ns
        {
            get => _ns;
            set
            {
                if (_ns != value)
                {
                    _ns = value;
                    OnPropertyChanged(nameof(Ns));
                }
            }
        }

        private List<Field> _field;
        public List<Field> Fields
        {
            get => _field;
            set
            {
                if (_field != value)
                {
                    _field = value;
                    OnPropertyChanged(nameof(Fields));
                }
            }
        }

        private Field? _selectedField;
        public Field? SelectedField
        {
            get => _selectedField;
            set
            {
                if (_selectedField != value)
                {
                    _selectedField = value;
                    _fieldXML = null; // Reset the field XML when the selected field changes
                    OnPropertyChanged(nameof(SelectedField));
                    OnPropertyChanged(nameof(FieldXML));
                    OnPropertyChanged(nameof(PageControlXml));
                    OnPropertyChanged(nameof(TabControlXml));
                }
            }
        }

        private string? _fieldXML;
        public string? FieldXML
        {
            get
            {
                if (_selectedField != null && string.IsNullOrEmpty(_fieldXML))
                {
                    var fieldNode = XDoc.Descendants("FIELD").FirstOrDefault(x => x.Attribute("refname")?.Value == _selectedField.RefName);
                    if (fieldNode != null)
                    {
                        return fieldNode.ToString();
                    }
                }
                return _fieldXML;
            }
            set
            {
                if (_fieldXML != value)
                {
                    if (SelectedField != null && value != null)
                    {
                        var fieldNode = XDoc.Descendants("FIELD").FirstOrDefault(x => x.Attribute("refname")?.Value == _selectedField.RefName);
                        if (fieldNode != null)
                        {
                            fieldNode.ReplaceWith(XElement.Parse(value));

                            var pageControlNode = XDoc.Descendants("Page").Descendants("Control").FirstOrDefault(x => x.Attribute("FieldName")?.Value == _selectedField.RefName);
                            if (pageControlNode != null)
                            {
                                pageControlNode.Attribute("FieldName")?.SetValue(XElement.Parse(value).Attribute("refname").Value);
                            }

                            var tabControlNode = XDoc.Descendants("Tab").Descendants("Control").FirstOrDefault(x => x.Attribute("FieldName")?.Value == _selectedField.RefName);
                            if (tabControlNode != null)
                            {
                                tabControlNode.Attribute("FieldName")?.SetValue(XElement.Parse(value).Attribute("refname").Value);
                            }
                        }
                    }
                    _fieldXML = value;
                    UpdateFieldDetails();
                    SelectedField = _field.Where(x => x.RefName == XElement.Parse(value).Attribute("refname").Value).FirstOrDefault();
                    OnPropertyChanged(nameof(FilteredFields));
                    OnPropertyChanged(nameof(FieldXML));
                    OnPropertyChanged(nameof(PageControlXml));
                    OnPropertyChanged(nameof(TabControlXml));
                }
            }
        }

        private string? _pageControlXml;
        public string? PageControlXml
        {
            get
            {
                if (_selectedField != null && string.IsNullOrEmpty(_pageControlXml))
                {
                    var pageNode = XDoc.Descendants("Page").FirstOrDefault(x => x.Attribute("Label")?.Value == _selectedField.Page.Label);
                    var sectionNode = pageNode?.Descendants("Section").Where(x => x.Attribute("Label")?.Value == _selectedField.Name.Split('>')[2].Trim(')').Trim()).First();
                    var controlNode = sectionNode?.Descendants("Control").FirstOrDefault(x => x.Attribute("FieldName")?.Value == _selectedField.RefName);
                    if (controlNode != null)
                    {
                        return controlNode.ToString();
                    }
                }
                return _pageControlXml;
            }
            set
            {
                if (_pageControlXml != value)
                {
                    if (SelectedField != null && value != null)
                    {
                        XDoc.Descendants("Page").Descendants("Control").Where(x => x.Attribute("FieldName")?.Value == _selectedField?.RefName).First().ReplaceWith(XElement.Parse(value));
                    }
                    _pageControlXml = value;
                    OnPropertyChanged(nameof(PageControlXml));
                }
            }
        }

        private string? _tabControlXml;
        public string? TabControlXml
        {
            get
            {
                if (_selectedField != null && string.IsNullOrEmpty(_tabControlXml))
                {
                    var tabNode = XDoc.Descendants("Tab").FirstOrDefault(x => x.Attribute("Label")?.Value == _selectedField.Tab.Label);
                    var groupNode = tabNode?.Descendants("Group").Where(x => x.Attribute("Label")?.Value == _selectedField.Name.Split('>')[2].Trim(')').Trim()).First();
                    var controlNode = groupNode?.Descendants("Control").FirstOrDefault(x => x.Attribute("FieldName")?.Value == _selectedField.RefName);
                    if (controlNode != null)
                    {
                        return controlNode.ToString();
                    }
                }
                return _tabControlXml;
            }
            set
            {
                if (_tabControlXml != value)
                {
                    if (SelectedField != null && value != null)
                    {
                        XDoc.Descendants("Tab").Descendants("Control").Where(x => x.Attribute("FieldName")?.Value == _selectedField?.RefName).First().ReplaceWith(XElement.Parse(value));
                    }
                    _tabControlXml = value;
                    OnPropertyChanged(nameof(TabControlXml));
                }
            }
        }

        private string? _fieldSearchText;
        public string? FieldSearchText
        {
            get => _fieldSearchText;
            set
            {
                if (_fieldSearchText != value)
                {
                    _fieldSearchText = value;
                    OnPropertyChanged(nameof(FieldSearchText));
                    OnPropertyChanged(nameof(FilteredFields));
                }
            }
        }

        public IEnumerable<Field> FilteredFields =>
            string.IsNullOrWhiteSpace(FieldSearchText)
                ? Fields
                : Fields?.Where(gl => gl.Name != null && gl.Name.Contains(FieldSearchText, StringComparison.OrdinalIgnoreCase));

        public ICommand AddAboveFieldCommand { get; }
        public ICommand AddBelowFieldCommand { get; }
        public ICommand RemoveFieldCommand { get; }
        public ICommand SaveTemplateCommand { get; }
        public ICommand MoveUpCommand { get; }
        public ICommand MoveDownCommand { get; }

        public ICommand ApplyTemplateCommand { get; }

        public FieldViewModel()
        {
            if (Directory.Exists("Templates") == false)
            {
                System.Windows.MessageBox.Show($"No Templates found in the path {Environment.NewLine}{ConfigurationManager.AppSettings["TemplatesLocation"]}", "Export Global Lists");
            }

            AvailableTemplates = Directory.GetFiles(ConfigurationManager.AppSettings["TemplatesLocation"], "*.xml").Select(Path.GetFileNameWithoutExtension).ToList();

            // Read and parse the environment list from App.config
            var envString = ConfigurationManager.AppSettings["EnvironmentList"];
            if (!string.IsNullOrWhiteSpace(envString))
            {
                Environments = envString.Split(',').Select(e => e.Trim()).ToList();
            }
            else
            {
                Environments = new List<string>();
            }
            _ns = XNamespace.Get("http://schemas.microsoft.com/VisualStudio/2008/workitemtracking/metadata");

            ProjectList = new ObservableCollection<CheckableItem>();
            foreach (var project in ConfigurationManager.AppSettings["ProjectList"].Split(',').Select(p => p.Trim()))
            {
                ProjectList.Add(new CheckableItem { Label = project, IsChecked = false });
            }

            TemplateList = new ObservableCollection<CheckableItem>();
            foreach (var file in Directory.GetFiles(ConfigurationManager.AppSettings["TemplatesLocation"], "*.xml"))
            {
                var templateName = Path.GetFileNameWithoutExtension(file);
                TemplateList.Add(new CheckableItem { Label = templateName, IsChecked = false });
            }

            foreach (var item in ProjectList)
            {
                item.PropertyChanged += OptionItem_PropertyChanged;
            }
            foreach (var item in TemplateList)
            {
                item.PropertyChanged += OptionItem_PropertyChanged;
            }

            AddAboveFieldCommand = new RelayCommand(ExecuteAddAboveFieldCommand, CanExecuteAddAboveFieldCommand);
            AddBelowFieldCommand = new RelayCommand(ExecuteAddBelowFieldCommand, CanExecuteAddBelowFieldCommand);
            RemoveFieldCommand = new RelayCommand(ExecuteRemoveFieldCommand, CanExecuteRemoveFieldCommand);
            SaveTemplateCommand = new RelayCommand(ExecuteSaveTemplateChangeCommand, CanExecuteSaveTemplateChangeCommand);
            MoveUpCommand = new RelayCommand(ExecuteMoveUpCommand, CanExecuteMoveUpCommand);
            MoveDownCommand = new RelayCommand(ExecuteMoveDownCommand, CanExecuteMoveDownCommand);
            ApplyTemplateCommand = new RelayCommand(ExecuteApplyTemplateCommand, CanExecuteApplyTemplateCommand);
        }

        private bool CanExecuteApplyTemplateCommand(object obj)
        {
            if (TotalProjectsSelected > 0 && TotalTemplatesSelected > 0 && SelectedEnvironment != null)
            {
                return true;
            }

            return false;
        }

        private void ExecuteApplyTemplateCommand(object obj)
        {

            try
            {
                foreach (var project in ProjectList.Where(p => p.IsChecked))
                {
                    foreach (var template in TemplateList.Where(t => t.IsChecked))
                    {
                        var process = new Process
                        {
                            StartInfo = new ProcessStartInfo
                            {
                                FileName = "witadmin",
                                Arguments = $"importwitd /collection:{EnvironmentUrl} /p:{project.Label} /f:{Path.Combine(ConfigurationManager.AppSettings["TemplatesLocation"], template.Label)}.xml",
                                RedirectStandardOutput = true,
                                RedirectStandardError = true,
                                UseShellExecute = false,
                                CreateNoWindow = true
                            }
                        };
                        process.Start();
                        string output = process.StandardOutput.ReadToEnd();
                        string error = process.StandardError.ReadToEnd();
                        process.WaitForExit();

                        if (process.ExitCode == 0)
                        {
                            
                        }
                        else
                        {
                            System.Windows.MessageBox.Show($"Import failed: {project.Label} {template.Label}----- {error}", "Import Global List");
                            throw new Exception($"Import failed: {project.Label} {template.Label}----- {error}");
                        }
                    }
                }

                System.Windows.MessageBox.Show($"Templates applied successfully.", "Import Global List");
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show($"Error: {ex.Message}", "Import Global List");
            }

        }

        private void OptionItem_PropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(CheckableItem.IsChecked))
            {
                var changedItem = sender as CheckableItem;
                if (ProjectList.Contains(changedItem))
                {
                    TotalProjectsSelected = ProjectList.Count(p => p.IsChecked);
                }
                else if (TemplateList.Contains(changedItem))
                {
                    TotalTemplatesSelected = TemplateList.Count(t => t.IsChecked);
                }
            }
        }


        private bool CanExecuteMoveDownCommand(object obj)
        {
            if (SelectedField != null && _field.IndexOf(SelectedField) < _field.Count - 1)
            {
                return true;
            }
            return false;
        }

        private void ExecuteMoveDownCommand(object obj)
        {
            var selectedFieldDefinition = XDoc.Descendants("FIELD").Where(x => x.Attribute("refname")?.Value == _selectedField?.RefName).FirstOrDefault();

            var selectedPageControlDefinition = XDoc.Descendants("Page").Descendants("Control").Where(x => x.Attribute("FieldName").Value == _selectedField?.RefName).First();

            var selectedTabControlDefinition = XDoc.Descendants("Tab").Descendants("Control").Where(x => x.Attribute("FieldName").Value == _selectedField?.RefName).First();

            var selectedFieldIndex = _field.IndexOf(SelectedField);
            var previousFieldObj = _field.ElementAtOrDefault(selectedFieldIndex + 1);
            var previousField = XDoc.Descendants("FIELD").Where(x => x.Attribute("refname")?.Value == previousFieldObj?.RefName).FirstOrDefault();

            var previousPageControl = XDoc.Descendants("Page").Descendants("Control").Where(x => x.Attribute("FieldName").Value == previousFieldObj.RefName).First();
            var previousTabControl = XDoc.Descendants("Tab").Descendants("Control").Where(x => x.Attribute("FieldName").Value == previousFieldObj.RefName).First();
            if (previousField != null)
            {
                selectedFieldDefinition?.Remove();
                previousField.AddAfterSelf(selectedFieldDefinition);
                selectedPageControlDefinition?.Remove();
                previousPageControl.AddAfterSelf(selectedPageControlDefinition);
                selectedTabControlDefinition?.Remove();
                previousTabControl.AddAfterSelf(selectedTabControlDefinition);
            }


            UpdateFieldDetails();
            OnPropertyChanged(nameof(FilteredFields));
            SelectedField = _field.Where(x => x.RefName == selectedFieldDefinition.Attribute("refname").Value).First();
        }

        private bool CanExecuteMoveUpCommand(object obj)
        {
            if (SelectedField != null && _field.IndexOf(SelectedField) > 0)
            {
                return true;
            }
            return false;
        }

        private void ExecuteMoveUpCommand(object obj)
        {
            var selectedFieldDefinition = XDoc.Descendants("FIELD").Where(x => x.Attribute("refname")?.Value == _selectedField?.RefName).FirstOrDefault();

            var selectedPageControlDefinition = XDoc.Descendants("Page").Descendants("Control").Where(x => x.Attribute("FieldName").Value == _selectedField?.RefName).First();

            var selectedTabControlDefinition = XDoc.Descendants("Tab").Descendants("Control").Where(x => x.Attribute("FieldName").Value == _selectedField?.RefName).First();

            var selectedFieldIndex = _field.IndexOf(SelectedField);
            var previousFieldObj = _field.ElementAtOrDefault(selectedFieldIndex - 1);
            var previousField = XDoc.Descendants("FIELD").Where(x => x.Attribute("refname")?.Value == previousFieldObj?.RefName).FirstOrDefault();

            var previousPageControl = XDoc.Descendants("Page").Descendants("Control").Where(x => x.Attribute("FieldName").Value == previousFieldObj.RefName).First();
            var previousTabControl = XDoc.Descendants("Tab").Descendants("Control").Where(x => x.Attribute("FieldName").Value == previousFieldObj.RefName).First();
            if (previousField != null)
            {
                selectedFieldDefinition?.Remove();
                previousField.AddBeforeSelf(selectedFieldDefinition);
                selectedPageControlDefinition?.Remove();
                previousPageControl.AddBeforeSelf(selectedPageControlDefinition);
                selectedTabControlDefinition?.Remove();
                previousTabControl.AddBeforeSelf(selectedTabControlDefinition);
            }


            UpdateFieldDetails();
            OnPropertyChanged(nameof(FilteredFields));
            SelectedField = _field.Where(x => x.RefName == selectedFieldDefinition.Attribute("refname").Value).First();

        }

        private bool CanExecuteSaveTemplateChangeCommand(object obj)
        {
            if (SelectedTemplate != null && XDoc != XDocument.Load($"{Path.Combine(ConfigurationManager.AppSettings["TemplatesLocation"], _selectedTemplate)}.xml"))
            {
                return true;
            }
            else
            {
                return false;
            }
        }

        private void ExecuteSaveTemplateChangeCommand(object obj)
        {
            if (SelectedTemplate == null || XDoc == null)
            {
                return;
            }
            XDoc.Save($"{Path.Combine(ConfigurationManager.AppSettings["TemplatesLocation"], _selectedTemplate)}.xml");
        }

        private void UpdateFieldDetails()
        {
            _field = new List<Field>();
            GetFieldDetails();

            foreach (var field in _field)
            {
                if (field.Page.Sections.Count > 0 && !string.IsNullOrEmpty(field.Page.Sections[0].Label))
                {
                    var section = field.Page.Sections.Where(x => x.Controls.Any(y => y.FieldName == field.RefName)).First();
                    field.Name = $"{field.Name} > ({field.Page.Label}>{section?.Label})";
                }
            }
        }

        private void UpdateStatesDetails()
        {
            var stateNode = XDoc.Descendants("STATE");
            States = new ObservableCollection<string>(stateNode.Select(x => x.Attribute("value")?.Value ?? string.Empty).ToList());
        }


        private void UpdateTransitionsDetails()
        {
            var transitionNode = XDoc.Descendants("TRANSITION");
            Transitions = new ObservableCollection<string>(transitionNode.Select(x => $"from:{x.Attribute("from")?.Value} to:{x.Attribute("to")?.Value}" ?? string.Empty).OrderBy(x => x).ToList());
        }

        private bool CanExecuteRemoveFieldCommand(object? arg)
        {
            if (SelectedField == null)
                return false;

            return true;
        }

        private void ExecuteRemoveFieldCommand(object? obj)
        {
            var field = _selectedField;
            var fieldDefinition = XDoc.Descendants("FIELD").Where(x => x.Attribute("refname")?.Value == _selectedField?.RefName).FirstOrDefault();

            var controls = XDoc.Descendants("Control").Where(x => x.Attribute("FieldName")?.Value == _selectedField?.RefName).ToList();
            foreach (var control in controls)
            {
                control.Remove();
            }
            if (fieldDefinition != null)
            {
                fieldDefinition.Remove();
                //XDoc.Save($"{Path.Combine(ConfigurationManager.AppSettings["TemplatesLocation"], _selectedTemplate)}.xml");
                _field.Remove(field);
                OnPropertyChanged(nameof(Fields));
                SelectedField = null;
            }
        }

        private bool CanExecuteAddBelowFieldCommand(object? arg)
        {
            if (SelectedField == null)
                return false;

            return true;
        }

        private void ExecuteAddBelowFieldCommand(object? obj)
        {
            AddNewFieldAndControl(true);
        }

        private bool CanExecuteAddAboveFieldCommand(object? arg)
        {
            if (SelectedField == null)
                return false;

            return true;
        }

        private void ExecuteAddAboveFieldCommand(object? obj)
        {
            AddNewFieldAndControl(false);
        }

        private void AddNewFieldAndControl(bool addAbove)
        {
            XElement field = XElement.Parse(dummyField);
            XElement control = XElement.Parse(dummyControl);


            var distinctFieldChilds = XDoc.Descendants("FIELD").Elements().Distinct();
            field.Add(distinctFieldChilds);

            var selectedFieldDefinition = XDoc.Descendants("FIELD").Where(x => x.Attribute("refname")?.Value == _selectedField?.RefName).FirstOrDefault();


            var selectedPageControlDefinition = XDoc.Descendants("Page").Descendants("Control").Where(x => x.Attribute("FieldName").Value == _selectedField?.RefName).First();


            var selectedTabControlDefinition = XDoc.Descendants("Tab").Descendants("Control").Where(x => x.Attribute("FieldName").Value == _selectedField?.RefName).First();
            var tabControl = control;
            tabControl.SetAttributeValue("LabelPosition", "Left");
            if (addAbove)
            {
                selectedFieldDefinition?.AddAfterSelf(field);
                selectedPageControlDefinition?.AddAfterSelf(control);
                selectedTabControlDefinition?.AddAfterSelf(tabControl);
            }
            else
            {
                selectedFieldDefinition?.AddBeforeSelf(field);
                selectedPageControlDefinition?.AddBeforeSelf(control);
                selectedTabControlDefinition?.AddBeforeSelf(tabControl);
            }
            //XDoc.Save($"{Path.Combine(ConfigurationManager.AppSettings["TemplatesLocation"], _selectedTemplate)}.xml");

            UpdateFieldDetails();
            OnPropertyChanged(nameof(FilteredFields));
            SelectedField = null;
        }


        public void GetFieldDetails()
        {

            var fieldNode = XDoc.Descendants("FIELD").Where(x => x.Parent.Parent.Name == "WorkItemType");
            var pageMappings = MapFieldToPageSection();
            var tabMappings = MapFieldToTabSection();
            foreach (var field in fieldNode)
            {
                var fieldName = field.Attribute("name")?.Value ?? string.Empty;
                var fieldRefName = field.Attribute("refname")?.Value ?? string.Empty;

                _field.Add(new Field
                {
                    Name = fieldName,
                    RefName = fieldRefName,
                    Page = GetPage(pageMappings, fieldRefName),
                    Tab = GetTab(tabMappings, fieldRefName)
                });
            }

            _field = _field.OrderBy(f => f.Page.Label).OrderBy(f => f.Page.Sections[0].Label).ToList();
        }

        private Page GetPage(List<Page> pageMappings, string fieldRefName)
        {
            foreach (var item in pageMappings)
            {
                foreach (var section in item.Sections)
                {
                    if (section.Label != string.Empty)
                    {
                        foreach (var control in section.Controls)
                        {
                            if (control.FieldName == fieldRefName)
                            {
                                return new Page
                                {
                                    Label = item.Label,
                                    Sections = new List<Section>
                                    {
                                        new Section
                                        {
                                            Label = section.Label,
                                            Controls = new List<Control>
                                            {
                                                new Control
                                                {
                                                    Label = control.Label,
                                                    FieldName=control.FieldName,
                                                    Type=control.Type
                                                }
                                            }
                                        }
                                    }
                                };

                            }
                        }
                    }
                }

            }
            return new Page { Label = string.Empty, Sections = new List<Section> { new Section { Label = string.Empty } } };
        }

        private Tab GetTab(List<Tab> tabMappings, string fieldRefName)
        {
            foreach (var item in tabMappings)
            {
                foreach (var group in item.Groups)
                {
                    if (group.Label != string.Empty)
                    {
                        foreach (var control in group.Controls)
                        {
                            if (control.FieldName == fieldRefName)
                            {
                                return new Tab
                                {
                                    Label = item.Label,
                                    Groups = new List<Group>
                                    {
                                        new Group
                                        {
                                            Label = group.Label,
                                            Controls = new List<Control>
                                            {
                                                new Control
                                                {
                                                    Label = control.Label,
                                                    FieldName=control.FieldName,
                                                    Type=control.Type
                                                }
                                            }
                                        }
                                    }
                                };
                            }
                        }
                    }
                }
            }
            return new Tab { Label = string.Empty, Groups = new List<Group>() };
        }

        public List<Page> MapFieldToPageSection()
        {
            //var mappings = new Dictionary<string, string>();
            var pageList = new List<Page>();

            foreach (var page in XDoc.Descendants("Page"))
            {
                var _page = new Page
                {
                    Label = page.Attribute("Label")?.Value ?? "",
                    Sections = new List<Section>()
                };
                var pageLabel = page.Attribute("Label")?.Value ?? "";

                foreach (var section in page.Descendants("Section"))
                {
                    _page.Sections.Add(new Section
                    {
                        Label = section.Attribute("Label")?.Value ?? "",
                        Controls = new List<Control>()
                    });
                    var sectionLabel = section.Attribute("Label")?.Value ?? "";

                    foreach (var control in section.Descendants("Control"))
                    {
                        _page.Sections.Last().Controls.Add(new Control
                        {
                            FieldName = control.Attribute("FieldName")?.Value ?? "",
                            Type = control.Attribute("Type")?.Value ?? "",
                            Label = control.Attribute("Label")?.Value ?? ""
                        });
                        var fieldName = control.Attribute("FieldName")?.Value;
                        if (!string.IsNullOrEmpty(fieldName))
                        {
                            string path = $"{pageLabel} > {sectionLabel}";
                            //mappings[fieldName] = path;
                        }
                    }
                }
                pageList.Add(_page);
            }


            return pageList;
        }

        public List<Tab> MapFieldToTabSection()
        {
            //var mappings = new Dictionary<string, string>();
            var tabList = new List<Tab>();
            foreach (var tab in XDoc.Descendants("Tab"))
            {
                var _tab = new Tab
                {
                    Label = tab.Attribute("Label")?.Value ?? "",
                    Id = tab.Attribute("Id")?.Value ?? "",
                    Groups = new List<Group>()
                };
                var tabLabel = tab.Attribute("Label")?.Value ?? "";

                foreach (var group in tab.Descendants("Group"))
                {
                    _tab.Groups.Add(new Group
                    {
                        Label = group.Attribute("Label")?.Value ?? "",
                        ColumnSpan = (int?)group.Attribute("ColumnSpan"),
                        Controls = new List<Control>()
                    });
                    var groupLabel = group.Attribute("Label")?.Value ?? "";

                    foreach (var control in group.Descendants("Control"))
                    {
                        _tab.Groups.Last().Controls.Add(new Control
                        {
                            FieldName = control.Attribute("FieldName")?.Value ?? "",
                            Type = control.Attribute("Type")?.Value ?? "",
                            Label = control.Attribute("Label")?.Value ?? ""
                        });
                        var fieldName = control.Attribute("FieldName")?.Value;
                        if (!string.IsNullOrEmpty(fieldName))
                        {
                            string path = $"{tabLabel} > {groupLabel}";
                            //mappings[fieldName] = path;
                        }
                    }
                }
                tabList.Add(_tab);

            }

            return tabList;
        }


        private void FetchEnvironmentUrl()
        {
            if (!string.IsNullOrWhiteSpace(SelectedEnvironment))
            {
                string key = $"{SelectedEnvironment}Url";
                EnvironmentUrl = ConfigurationManager.AppSettings[key] ?? string.Empty;
            }
            else
            {
                EnvironmentUrl = string.Empty;
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}