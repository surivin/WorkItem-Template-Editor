using System.Xml.Serialization;

namespace WorkItem_Template_Editor.Model
{
    public class Field
    {
        public string Name { get; set; } = string.Empty;
        public string RefName { get; set; } = string.Empty;
        public Page Page { get; set; } 
        public Tab Tab { get; set; } 
        public string Group { get; set; } = string.Empty;
    }


    public class Page
    {
        public string Label { get; set; }

        public List<Section> Sections { get; set; } = new();
    }

    public class Section
    {
        public string Label { get; set; }

        //public List<Column> Columns { get; set; } = new();
        public List<Control> Controls { get; set; } = new();
    }

    public class Column
    {
        public int PercentWidth { get; set; }

        public List<Control> Controls { get; set; } = new();
    }

    public class Control
    {
        public string FieldName { get; set; }

        public string Type { get; set; }

        public string Label { get; set; }
    }

    public class Tab
    {
        public string Label { get; set; } = string.Empty;
        public string Id { get; set; } = string.Empty;
        public List<Group> Groups { get; set; } = new();
    }

    public class Group
    {
        public string Label { get; set; } = string.Empty;
        public int? ColumnSpan { get; set; } // Optional
        public List<Control> Controls { get; set; } = new();
    }
}