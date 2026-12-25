namespace Birds3D.Shell
{
    partial class SettingsForm
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(SettingsForm));
            RootTableLayoutPanel = new System.Windows.Forms.TableLayoutPanel();
            PagesTabControl = new System.Windows.Forms.TabControl();
            GeneralTabPage = new System.Windows.Forms.TabPage();
            GeneralTableLayoutPanel = new System.Windows.Forms.TableLayoutPanel();
            MinutesLabel = new System.Windows.Forms.Label();
            MinutesNumericUpDown = new System.Windows.Forms.NumericUpDown();
            FlockSizeLabel = new System.Windows.Forms.Label();
            FlockSizeComboBox = new System.Windows.Forms.ComboBox();
            VisitorsLabel = new System.Windows.Forms.Label();
            VisitorsComboBox = new System.Windows.Forms.ComboBox();
            ScenesLabel = new System.Windows.Forms.Label();
            ScenesCheckedListBox = new System.Windows.Forms.CheckedListBox();
            RealSizesCheckBox = new System.Windows.Forms.CheckBox();
            AllMonitorsCheckBox = new System.Windows.Forms.CheckBox();
            AirplaneTabPage = new System.Windows.Forms.TabPage();
            AirplaneTableLayoutPanel = new System.Windows.Forms.TableLayoutPanel();
            AirplaneCheckBox = new System.Windows.Forms.CheckBox();
            MessagesLabel = new System.Windows.Forms.Label();
            MessagesListView = new System.Windows.Forms.ListView();
            MessageColumnHeader = new System.Windows.Forms.ColumnHeader();
            MessageButtonsFlowLayoutPanel = new System.Windows.Forms.FlowLayoutPanel();
            AddMessageButton = new System.Windows.Forms.Button();
            EditMessageButton = new System.Windows.Forms.Button();
            RemoveMessageButton = new System.Windows.Forms.Button();
            AirplaneHintLabel = new System.Windows.Forms.Label();
            AboutTabPage = new System.Windows.Forms.TabPage();
            AboutTableLayoutPanel = new System.Windows.Forms.TableLayoutPanel();
            IconPictureBox = new System.Windows.Forms.PictureBox();
            ProductLabel = new System.Windows.Forms.Label();
            VersionLabel = new System.Windows.Forms.Label();
            CopyrightLabel = new System.Windows.Forms.Label();
            LicenseLabel = new System.Windows.Forms.Label();
            WebsiteLinkLabel = new System.Windows.Forms.LinkLabel();
            ButtonsFlowLayoutPanel = new System.Windows.Forms.FlowLayoutPanel();
            DialogCancelButton = new System.Windows.Forms.Button();
            OkButton = new System.Windows.Forms.Button();
            RootTableLayoutPanel.SuspendLayout();
            PagesTabControl.SuspendLayout();
            GeneralTabPage.SuspendLayout();
            GeneralTableLayoutPanel.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)MinutesNumericUpDown).BeginInit();
            AirplaneTabPage.SuspendLayout();
            AirplaneTableLayoutPanel.SuspendLayout();
            MessageButtonsFlowLayoutPanel.SuspendLayout();
            AboutTabPage.SuspendLayout();
            AboutTableLayoutPanel.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)IconPictureBox).BeginInit();
            ButtonsFlowLayoutPanel.SuspendLayout();
            SuspendLayout();
            // 
            // RootTableLayoutPanel
            // 
            resources.ApplyResources(RootTableLayoutPanel, "RootTableLayoutPanel");
            RootTableLayoutPanel.Controls.Add(PagesTabControl, 0, 0);
            RootTableLayoutPanel.Controls.Add(ButtonsFlowLayoutPanel, 0, 1);
            RootTableLayoutPanel.Name = "RootTableLayoutPanel";
            // 
            // PagesTabControl
            // 
            PagesTabControl.Controls.Add(GeneralTabPage);
            PagesTabControl.Controls.Add(AirplaneTabPage);
            PagesTabControl.Controls.Add(AboutTabPage);
            resources.ApplyResources(PagesTabControl, "PagesTabControl");
            PagesTabControl.Name = "PagesTabControl";
            PagesTabControl.SelectedIndex = 0;
            // 
            // GeneralTabPage
            // 
            GeneralTabPage.Controls.Add(GeneralTableLayoutPanel);
            resources.ApplyResources(GeneralTabPage, "GeneralTabPage");
            GeneralTabPage.Name = "GeneralTabPage";
            GeneralTabPage.UseVisualStyleBackColor = true;
            // 
            // GeneralTableLayoutPanel
            // 
            resources.ApplyResources(GeneralTableLayoutPanel, "GeneralTableLayoutPanel");
            GeneralTableLayoutPanel.Controls.Add(MinutesLabel, 0, 0);
            GeneralTableLayoutPanel.Controls.Add(MinutesNumericUpDown, 1, 0);
            GeneralTableLayoutPanel.Controls.Add(FlockSizeLabel, 0, 1);
            GeneralTableLayoutPanel.Controls.Add(FlockSizeComboBox, 1, 1);
            GeneralTableLayoutPanel.Controls.Add(VisitorsLabel, 0, 2);
            GeneralTableLayoutPanel.Controls.Add(VisitorsComboBox, 1, 2);
            GeneralTableLayoutPanel.Controls.Add(ScenesLabel, 0, 3);
            GeneralTableLayoutPanel.Controls.Add(ScenesCheckedListBox, 0, 4);
            GeneralTableLayoutPanel.Controls.Add(RealSizesCheckBox, 0, 5);
            GeneralTableLayoutPanel.Controls.Add(AllMonitorsCheckBox, 0, 6);
            GeneralTableLayoutPanel.Name = "GeneralTableLayoutPanel";
            // 
            // MinutesLabel
            // 
            resources.ApplyResources(MinutesLabel, "MinutesLabel");
            MinutesLabel.Name = "MinutesLabel";
            // 
            // MinutesNumericUpDown
            // 
            resources.ApplyResources(MinutesNumericUpDown, "MinutesNumericUpDown");
            MinutesNumericUpDown.DecimalPlaces = 1;
            MinutesNumericUpDown.Increment = new decimal(new int[] { 5, 0, 0, 65536 });
            MinutesNumericUpDown.Name = "MinutesNumericUpDown";
            // 
            // FlockSizeLabel
            // 
            resources.ApplyResources(FlockSizeLabel, "FlockSizeLabel");
            FlockSizeLabel.Name = "FlockSizeLabel";
            // 
            // FlockSizeComboBox
            // 
            resources.ApplyResources(FlockSizeComboBox, "FlockSizeComboBox");
            FlockSizeComboBox.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            FlockSizeComboBox.FormattingEnabled = true;
            FlockSizeComboBox.Items.AddRange(new object[] { resources.GetString("FlockSizeComboBox.Items"), resources.GetString("FlockSizeComboBox.Items1"), resources.GetString("FlockSizeComboBox.Items2") });
            FlockSizeComboBox.Name = "FlockSizeComboBox";
            // 
            // VisitorsLabel
            // 
            resources.ApplyResources(VisitorsLabel, "VisitorsLabel");
            VisitorsLabel.Name = "VisitorsLabel";
            // 
            // VisitorsComboBox
            // 
            resources.ApplyResources(VisitorsComboBox, "VisitorsComboBox");
            VisitorsComboBox.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            VisitorsComboBox.FormattingEnabled = true;
            VisitorsComboBox.Items.AddRange(new object[] { resources.GetString("VisitorsComboBox.Items"), resources.GetString("VisitorsComboBox.Items1"), resources.GetString("VisitorsComboBox.Items2"), resources.GetString("VisitorsComboBox.Items3") });
            VisitorsComboBox.Name = "VisitorsComboBox";
            // 
            // ScenesLabel
            // 
            resources.ApplyResources(ScenesLabel, "ScenesLabel");
            GeneralTableLayoutPanel.SetColumnSpan(ScenesLabel, 2);
            ScenesLabel.Name = "ScenesLabel";
            // 
            // ScenesCheckedListBox
            // 
            resources.ApplyResources(ScenesCheckedListBox, "ScenesCheckedListBox");
            ScenesCheckedListBox.CheckOnClick = true;
            GeneralTableLayoutPanel.SetColumnSpan(ScenesCheckedListBox, 2);
            ScenesCheckedListBox.FormattingEnabled = true;
            ScenesCheckedListBox.Name = "ScenesCheckedListBox";
            // 
            // RealSizesCheckBox
            // 
            resources.ApplyResources(RealSizesCheckBox, "RealSizesCheckBox");
            GeneralTableLayoutPanel.SetColumnSpan(RealSizesCheckBox, 2);
            RealSizesCheckBox.Name = "RealSizesCheckBox";
            RealSizesCheckBox.UseVisualStyleBackColor = true;
            // 
            // AllMonitorsCheckBox
            // 
            resources.ApplyResources(AllMonitorsCheckBox, "AllMonitorsCheckBox");
            GeneralTableLayoutPanel.SetColumnSpan(AllMonitorsCheckBox, 2);
            AllMonitorsCheckBox.Name = "AllMonitorsCheckBox";
            AllMonitorsCheckBox.UseVisualStyleBackColor = true;
            // 
            // AirplaneTabPage
            // 
            AirplaneTabPage.Controls.Add(AirplaneTableLayoutPanel);
            resources.ApplyResources(AirplaneTabPage, "AirplaneTabPage");
            AirplaneTabPage.Name = "AirplaneTabPage";
            AirplaneTabPage.UseVisualStyleBackColor = true;
            // 
            // AirplaneTableLayoutPanel
            // 
            resources.ApplyResources(AirplaneTableLayoutPanel, "AirplaneTableLayoutPanel");
            AirplaneTableLayoutPanel.Controls.Add(AirplaneCheckBox, 0, 0);
            AirplaneTableLayoutPanel.Controls.Add(MessagesLabel, 0, 1);
            AirplaneTableLayoutPanel.Controls.Add(MessagesListView, 0, 2);
            AirplaneTableLayoutPanel.Controls.Add(MessageButtonsFlowLayoutPanel, 1, 2);
            AirplaneTableLayoutPanel.Controls.Add(AirplaneHintLabel, 0, 3);
            AirplaneTableLayoutPanel.Name = "AirplaneTableLayoutPanel";
            // 
            // AirplaneCheckBox
            // 
            resources.ApplyResources(AirplaneCheckBox, "AirplaneCheckBox");
            AirplaneTableLayoutPanel.SetColumnSpan(AirplaneCheckBox, 2);
            AirplaneCheckBox.Name = "AirplaneCheckBox";
            AirplaneCheckBox.UseVisualStyleBackColor = true;
            AirplaneCheckBox.CheckedChanged += AirplaneCheckBox_CheckedChanged;
            // 
            // MessagesLabel
            // 
            resources.ApplyResources(MessagesLabel, "MessagesLabel");
            AirplaneTableLayoutPanel.SetColumnSpan(MessagesLabel, 2);
            MessagesLabel.Name = "MessagesLabel";
            // 
            // MessagesListView
            // 
            MessagesListView.Columns.AddRange(new System.Windows.Forms.ColumnHeader[] { MessageColumnHeader });
            resources.ApplyResources(MessagesListView, "MessagesListView");
            MessagesListView.FullRowSelect = true;
            MessagesListView.HeaderStyle = System.Windows.Forms.ColumnHeaderStyle.None;
            MessagesListView.LabelEdit = true;
            MessagesListView.MultiSelect = false;
            MessagesListView.Name = "MessagesListView";
            MessagesListView.UseCompatibleStateImageBehavior = false;
            MessagesListView.View = System.Windows.Forms.View.Details;
            MessagesListView.AfterLabelEdit += MessagesListView_AfterLabelEdit;
            MessagesListView.ItemActivate += EditMessageButton_Click;
            MessagesListView.KeyDown += MessagesListView_KeyDown;
            MessagesListView.SelectedIndexChanged += MessagesListView_SelectedIndexChanged;
            // 
            // MessageColumnHeader
            // 
            resources.ApplyResources(MessageColumnHeader, "MessageColumnHeader");
            // 
            // MessageButtonsFlowLayoutPanel
            // 
            resources.ApplyResources(MessageButtonsFlowLayoutPanel, "MessageButtonsFlowLayoutPanel");
            MessageButtonsFlowLayoutPanel.Controls.Add(AddMessageButton);
            MessageButtonsFlowLayoutPanel.Controls.Add(EditMessageButton);
            MessageButtonsFlowLayoutPanel.Controls.Add(RemoveMessageButton);
            MessageButtonsFlowLayoutPanel.Name = "MessageButtonsFlowLayoutPanel";
            // 
            // AddMessageButton
            // 
            resources.ApplyResources(AddMessageButton, "AddMessageButton");
            AddMessageButton.Name = "AddMessageButton";
            AddMessageButton.UseVisualStyleBackColor = true;
            AddMessageButton.Click += AddMessageButton_Click;
            // 
            // EditMessageButton
            // 
            resources.ApplyResources(EditMessageButton, "EditMessageButton");
            EditMessageButton.Name = "EditMessageButton";
            EditMessageButton.UseVisualStyleBackColor = true;
            EditMessageButton.Click += EditMessageButton_Click;
            // 
            // RemoveMessageButton
            // 
            resources.ApplyResources(RemoveMessageButton, "RemoveMessageButton");
            RemoveMessageButton.Name = "RemoveMessageButton";
            RemoveMessageButton.UseVisualStyleBackColor = true;
            RemoveMessageButton.Click += RemoveMessageButton_Click;
            // 
            // AirplaneHintLabel
            // 
            resources.ApplyResources(AirplaneHintLabel, "AirplaneHintLabel");
            AirplaneTableLayoutPanel.SetColumnSpan(AirplaneHintLabel, 2);
            AirplaneHintLabel.Name = "AirplaneHintLabel";
            // 
            // AboutTabPage
            // 
            AboutTabPage.Controls.Add(AboutTableLayoutPanel);
            resources.ApplyResources(AboutTabPage, "AboutTabPage");
            AboutTabPage.Name = "AboutTabPage";
            AboutTabPage.UseVisualStyleBackColor = true;
            // 
            // AboutTableLayoutPanel
            // 
            resources.ApplyResources(AboutTableLayoutPanel, "AboutTableLayoutPanel");
            AboutTableLayoutPanel.Controls.Add(IconPictureBox, 0, 0);
            AboutTableLayoutPanel.Controls.Add(ProductLabel, 1, 0);
            AboutTableLayoutPanel.Controls.Add(VersionLabel, 1, 1);
            AboutTableLayoutPanel.Controls.Add(CopyrightLabel, 1, 2);
            AboutTableLayoutPanel.Controls.Add(LicenseLabel, 1, 3);
            AboutTableLayoutPanel.Controls.Add(WebsiteLinkLabel, 1, 4);
            AboutTableLayoutPanel.Name = "AboutTableLayoutPanel";
            // 
            // IconPictureBox
            // 
            resources.ApplyResources(IconPictureBox, "IconPictureBox");
            IconPictureBox.Name = "IconPictureBox";
            AboutTableLayoutPanel.SetRowSpan(IconPictureBox, 5);
            IconPictureBox.TabStop = false;
            // 
            // ProductLabel
            // 
            resources.ApplyResources(ProductLabel, "ProductLabel");
            ProductLabel.Name = "ProductLabel";
            // 
            // VersionLabel
            // 
            resources.ApplyResources(VersionLabel, "VersionLabel");
            VersionLabel.Name = "VersionLabel";
            // 
            // CopyrightLabel
            // 
            resources.ApplyResources(CopyrightLabel, "CopyrightLabel");
            CopyrightLabel.Name = "CopyrightLabel";
            // 
            // LicenseLabel
            // 
            resources.ApplyResources(LicenseLabel, "LicenseLabel");
            LicenseLabel.Name = "LicenseLabel";
            // 
            // WebsiteLinkLabel
            // 
            resources.ApplyResources(WebsiteLinkLabel, "WebsiteLinkLabel");
            WebsiteLinkLabel.Name = "WebsiteLinkLabel";
            WebsiteLinkLabel.TabStop = true;
            WebsiteLinkLabel.LinkClicked += WebsiteLinkLabel_LinkClicked;
            // 
            // ButtonsFlowLayoutPanel
            // 
            resources.ApplyResources(ButtonsFlowLayoutPanel, "ButtonsFlowLayoutPanel");
            ButtonsFlowLayoutPanel.Controls.Add(DialogCancelButton);
            ButtonsFlowLayoutPanel.Controls.Add(OkButton);
            ButtonsFlowLayoutPanel.Name = "ButtonsFlowLayoutPanel";
            // 
            // DialogCancelButton
            // 
            resources.ApplyResources(DialogCancelButton, "DialogCancelButton");
            DialogCancelButton.DialogResult = System.Windows.Forms.DialogResult.Cancel;
            DialogCancelButton.Name = "DialogCancelButton";
            DialogCancelButton.UseVisualStyleBackColor = true;
            // 
            // OkButton
            // 
            resources.ApplyResources(OkButton, "OkButton");
            OkButton.DialogResult = System.Windows.Forms.DialogResult.OK;
            OkButton.Name = "OkButton";
            OkButton.UseVisualStyleBackColor = true;
            OkButton.Click += OkButton_Click;
            // 
            // SettingsForm
            // 
            AcceptButton = OkButton;
            resources.ApplyResources(this, "$this");
            AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            CancelButton = DialogCancelButton;
            Controls.Add(RootTableLayoutPanel);
            FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            Name = "SettingsForm";
            RootTableLayoutPanel.ResumeLayout(false);
            RootTableLayoutPanel.PerformLayout();
            PagesTabControl.ResumeLayout(false);
            GeneralTabPage.ResumeLayout(false);
            GeneralTableLayoutPanel.ResumeLayout(false);
            GeneralTableLayoutPanel.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)MinutesNumericUpDown).EndInit();
            AirplaneTabPage.ResumeLayout(false);
            AirplaneTableLayoutPanel.ResumeLayout(false);
            AirplaneTableLayoutPanel.PerformLayout();
            MessageButtonsFlowLayoutPanel.ResumeLayout(false);
            AboutTabPage.ResumeLayout(false);
            AboutTableLayoutPanel.ResumeLayout(false);
            AboutTableLayoutPanel.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)IconPictureBox).EndInit();
            ButtonsFlowLayoutPanel.ResumeLayout(false);
            ButtonsFlowLayoutPanel.PerformLayout();
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private System.Windows.Forms.TableLayoutPanel RootTableLayoutPanel;
        private System.Windows.Forms.TabControl PagesTabControl;
        private System.Windows.Forms.TabPage GeneralTabPage;
        private System.Windows.Forms.TableLayoutPanel GeneralTableLayoutPanel;
        private System.Windows.Forms.Label MinutesLabel;
        private System.Windows.Forms.NumericUpDown MinutesNumericUpDown;
        private System.Windows.Forms.Label FlockSizeLabel;
        private System.Windows.Forms.ComboBox FlockSizeComboBox;
        private System.Windows.Forms.Label VisitorsLabel;
        private System.Windows.Forms.ComboBox VisitorsComboBox;
        private System.Windows.Forms.Label ScenesLabel;
        private System.Windows.Forms.CheckedListBox ScenesCheckedListBox;
        private System.Windows.Forms.CheckBox RealSizesCheckBox;
        private System.Windows.Forms.CheckBox AllMonitorsCheckBox;
        private System.Windows.Forms.TabPage AirplaneTabPage;
        private System.Windows.Forms.TableLayoutPanel AirplaneTableLayoutPanel;
        private System.Windows.Forms.CheckBox AirplaneCheckBox;
        private System.Windows.Forms.Label MessagesLabel;
        private System.Windows.Forms.ListView MessagesListView;
        private System.Windows.Forms.ColumnHeader MessageColumnHeader;
        private System.Windows.Forms.FlowLayoutPanel MessageButtonsFlowLayoutPanel;
        private System.Windows.Forms.Button AddMessageButton;
        private System.Windows.Forms.Button EditMessageButton;
        private System.Windows.Forms.Button RemoveMessageButton;
        private System.Windows.Forms.Label AirplaneHintLabel;
        private System.Windows.Forms.TabPage AboutTabPage;
        private System.Windows.Forms.TableLayoutPanel AboutTableLayoutPanel;
        private System.Windows.Forms.PictureBox IconPictureBox;
        private System.Windows.Forms.Label ProductLabel;
        private System.Windows.Forms.Label VersionLabel;
        private System.Windows.Forms.Label CopyrightLabel;
        private System.Windows.Forms.Label LicenseLabel;
        private System.Windows.Forms.LinkLabel WebsiteLinkLabel;
        private System.Windows.Forms.FlowLayoutPanel ButtonsFlowLayoutPanel;
        private System.Windows.Forms.Button DialogCancelButton;
        private System.Windows.Forms.Button OkButton;
    }
}
