# Inventário de UI, UX e DX — 26/11/2026

Leitura dos arquivos-fonte de todos os componentes públicos do manifesto local. A presença de @attributes em algum ponto do arquivo não prova repasse na raiz. A busca de exemplos considera tags diretas em páginas Razor do showcase, incluindo snippets. Componentes compostos, exemplos dinâmicos e builders podem não aparecer. As três colunas booleanas indicam presença textual de bloco C#, arquivo parcial e splat de atributos.

| Componente | Categoria | Fonte | @code | Parcial | Splat | Exemplos diretos |
|---|---|---|---|---|---|---|
| OmniAiConversation | Ai | [Fonte](../src/Omni.Blazor.Ai/Components/Ai/OmniAiConversation.razor) | True | False | True | AiConversationPage |
| OmniCitation | Ai | [Fonte](../src/Omni.Blazor/Components/Ai/OmniCitation.razor) | True | False | True | CitationPage, MessagePage |
| OmniMessage | Ai | [Fonte](../src/Omni.Blazor/Components/Ai/OmniMessage.razor) | True | False | True | MessagePage |
| OmniPromptInput | Ai | [Fonte](../src/Omni.Blazor/Components/Ai/OmniPromptInput.razor) | True | False | True | PromptInputPage |
| OmniStreamingText | Ai | [Fonte](../src/Omni.Blazor/Components/Ai/OmniStreamingText.razor) | True | False | True | StreamingTextPage |
| OmniSuggestionChips | Ai | [Fonte](../src/Omni.Blazor/Components/Ai/OmniSuggestionChips.razor) | True | False | True | SuggestionChipsPage |
| OmniThinkingBlock | Ai | [Fonte](../src/Omni.Blazor/Components/Ai/OmniThinkingBlock.razor) | True | False | True | MessagePage, ThinkingBlockPage |
| OmniButton | Buttons | [Fonte](../src/Omni.Blazor/Components/Buttons/OmniButton.razor) | True | False | True | AccessibleDialogDemo, AddAppointmentDialog, AiConversationPage, AlertPage, AuditRegressionsPage, BadgeChipPage, BottomSheetPage, ButtonPage, CardPage, CarouselPage, ChatPage, ConnectionStatusPage, ContainerPage, ContextMenuPage, DataFormPage, DataGridBulkSelectionExample, DataGridDateGroupingPage, DataGridEmptyStateExample, DataGridFormPage, DataGridGroupingExample, DataGridHierarchyTreeExample, DataImportPage, DatePickerPage, DiagramCanvasPage, DialogPage, EditAppointmentDialog, EnterAsTabDialogDemo, ExitPromptPage, FabPage, FormValidationPage, GetStarted, HotkeysPage, LayoutPage, Loading, MarketingPage, MediaQueryPage, MenuBarPage, NotificationPage, OverlayPage, PopoverPage, ScrollManagerPage, SplitterPage, StackPage, StreamingTextPage, SwipeAreaPage, TooltipPage, TourPage, TransferQueuePage, UxMarkersPage, Wf01AppBarOnly, Wf07TopBottomBar, Wf08Marketing, Wf11PdvWorkspace, WireframesPage, WorkflowDesignerPage |
| OmniFab | Buttons | [Fonte](../src/Omni.Blazor/Components/Buttons/OmniFab.razor) | True | False | True | FabPage |
| OmniFabMenu | Buttons | [Fonte](../src/Omni.Blazor/Components/Buttons/OmniFabMenu.razor) | True | False | True | FabPage |
| OmniFabMenuItem | Buttons | [Fonte](../src/Omni.Blazor/Components/Buttons/OmniFabMenuItem.razor) | True | False | True | FabPage |
| OmniScrollToTopButton | Buttons | [Fonte](../src/Omni.Blazor/Components/Buttons/OmniScrollToTopButton.razor) | True | False | True | FabPage |
| OmniSocialButton | Buttons | [Fonte](../src/Omni.Blazor/Components/Buttons/OmniSocialButton.razor) | True | False | True | AuthLayoutPage, SocialButtonPage |
| OmniSplitButton | Buttons | [Fonte](../src/Omni.Blazor/Components/Buttons/OmniSplitButton.razor) | True | False | True | SplitToggleButtonPage |
| OmniToggleButton | Buttons | [Fonte](../src/Omni.Blazor/Components/Buttons/OmniToggleButton.razor) | True | False | True | SplitToggleButtonPage |
| OmniChat | Data | [Fonte](../src/Omni.Blazor/Components/Data/Chat/OmniChat.razor) | True | False | True | ChatPage, LocalizationPage |
| OmniDataFilter | Data | [Fonte](../src/Omni.Blazor/Components/Data/DataFilter/OmniDataFilter.razor) | False | True | True | DataFilterPage |
| OmniDataFilterItem | Data | [Fonte](../src/Omni.Blazor/Components/Data/DataFilter/OmniDataFilterItem.razor) | True | False | False | indireto ou ausente |
| OmniDataGrid | Data | [Fonte](../src/Omni.Blazor/Components/Data/OmniDataGrid.razor) | True | True | True | AuditRegressionsPage, CardPage, DataGridAggregationsExample, DataGridBasicExample, DataGridBulkSelectionExample, DataGridDateGroupingPage, DataGridEmptyStateExample, DataGridFilterExample, DataGridFluentSchemaExample, DataGridFrozenColumnsExample, DataGridGroupingExample, DataGridHierarchyTreeExample, DataGridKeyboardExample, DataGridMasterDetailExample, DataGridResizeExample, DataGridServerExample, DataGridVirtualHierarchyExample, DataGridVirtualOrdersExample, LayoutPage |
| OmniDataGridColumn | Data | [Fonte](../src/Omni.Blazor/Components/Data/OmniDataGridColumn.razor) | True | False | False | AuditRegressionsPage, CardPage, DataGridAggregationsExample, DataGridBasicExample, DataGridBulkSelectionExample, DataGridDateGroupingPage, DataGridEmptyStateExample, DataGridFilterExample, DataGridFrozenColumnsExample, DataGridGroupingExample, DataGridHierarchyTreeExample, DataGridKeyboardExample, DataGridMasterDetailExample, DataGridResizeExample, DataGridServerExample, DataGridVirtualHierarchyExample, DataGridVirtualOrdersExample, EntityPickerPage |
| OmniDataGridForm | Data | [Fonte](../src/Omni.Blazor/Components/Data/OmniDataGridForm.razor) | False | True | True | DataGridFormPage |
| OmniDataImport | Data | [Fonte](../src/Omni.Blazor/Components/Data/OmniDataImport.razor) | False | True | True | DataImportPage |
| OmniDayView | Data | [Fonte](../src/Omni.Blazor/Components/Data/Scheduler/OmniDayView.razor) | True | False | False | SchedulerPage |
| OmniDiagramCanvas | Data | [Fonte](../src/Omni.Blazor/Components/Data/Diagram/OmniDiagramCanvas.razor) | True | False | True | DiagramCanvasPage |
| OmniDropZone | Data | [Fonte](../src/Omni.Blazor/Components/Data/OmniDropZone.razor) | True | False | True | DropZonePage |
| OmniDropZoneContainer | Data | [Fonte](../src/Omni.Blazor/Components/Data/OmniDropZoneContainer.razor) | True | False | True | DropZonePage |
| OmniDropZoneItem | Data | [Fonte](../src/Omni.Blazor/Components/Data/OmniDropZoneItem.razor) | True | False | True | indireto ou ausente |
| OmniFileManager | Data | [Fonte](../src/Omni.Blazor/Components/Data/OmniFileManager.razor) | False | True | True | FileManagerPage |
| OmniGantt | Data | [Fonte](../src/Omni.Blazor/Components/Data/Gantt/OmniGantt.razor) | True | True | True | GanttPage |
| OmniGanttColumn | Data | [Fonte](../src/Omni.Blazor/Components/Data/Gantt/OmniGanttColumn.razor) | True | False | False | GanttFormPage, GanttPage |
| OmniGanttForm | Data | [Fonte](../src/Omni.Blazor/Components/Data/Gantt/OmniGanttForm.razor) | False | True | False | GanttFormPage |
| OmniHtmlEditor | Data | [Fonte](../src/Omni.Blazor/Components/Data/HtmlEditor/OmniHtmlEditor.razor) | True | True | True | AuditRegressionsPage, HtmlEditorPage |
| OmniHtmlEditorButton | Data | [Fonte](../src/Omni.Blazor/Components/Data/HtmlEditor/OmniHtmlEditorButton.razor) | True | False | False | HtmlEditorPage |
| OmniKanban | Data | [Fonte](../src/Omni.Blazor/Components/Data/OmniKanban.razor) | True | False | True | KanbanPage |
| OmniKanbanForm | Data | [Fonte](../src/Omni.Blazor/Components/Data/OmniKanbanForm.razor) | False | True | False | KanbanFormPage |
| OmniMonthView | Data | [Fonte](../src/Omni.Blazor/Components/Data/Scheduler/OmniMonthView.razor) | True | False | True | SchedulerPage |
| OmniMultiDayView | Data | [Fonte](../src/Omni.Blazor/Components/Data/Scheduler/OmniMultiDayView.razor) | True | False | False | SchedulerPage |
| OmniPivotColumn | Data | [Fonte](../src/Omni.Blazor/Components/Data/Pivot/OmniPivotColumn.cs) | False | False | False | PivotGridPage |
| OmniPivotGrid | Data | [Fonte](../src/Omni.Blazor/Components/Data/Pivot/OmniPivotGrid.razor) | False | True | True | PivotGridPage |
| OmniPivotRow | Data | [Fonte](../src/Omni.Blazor/Components/Data/Pivot/OmniPivotRow.cs) | False | False | False | PivotGridPage |
| OmniPivotValue | Data | [Fonte](../src/Omni.Blazor/Components/Data/Pivot/OmniPivotValue.cs) | False | False | False | PivotGridPage |
| OmniScheduler | Data | [Fonte](../src/Omni.Blazor/Components/Data/Scheduler/OmniScheduler.razor) | True | True | True | SchedulerPage |
| OmniSchedulerForm | Data | [Fonte](../src/Omni.Blazor/Components/Data/Scheduler/OmniSchedulerForm.razor) | False | True | False | SchedulerFormPage |
| OmniTree | Data | [Fonte](../src/Omni.Blazor/Components/Data/Tree/OmniTree.razor) | True | False | True | TreePage |
| OmniTreeGrid | Data | [Fonte](../src/Omni.Blazor/Components/Data/OmniTreeGrid.razor) | False | True | True | TreeGridPage |
| OmniTreeGridColumn | Data | [Fonte](../src/Omni.Blazor/Components/Data/OmniTreeGridColumn.razor) | True | False | False | TreeGridPage |
| OmniTreeItem | Data | [Fonte](../src/Omni.Blazor/Components/Data/Tree/OmniTreeItem.razor) | True | False | True | TreePage |
| OmniTreeLevel | Data | [Fonte](../src/Omni.Blazor/Components/Data/Tree/OmniTreeLevel.razor) | True | False | False | TreePage |
| OmniVirtualize | Data | [Fonte](../src/Omni.Blazor/Components/Data/OmniVirtualize.razor) | True | False | True | VirtualizePage |
| OmniWeekView | Data | [Fonte](../src/Omni.Blazor/Components/Data/Scheduler/OmniWeekView.razor) | True | False | False | SchedulerPage |
| OmniWorkflowDesigner | Data | [Fonte](../src/Omni.Blazor/Components/Data/Diagram/OmniWorkflowDesigner.razor) | False | True | True | WorkflowDesignerPage |
| OmniYearPlannerView | Data | [Fonte](../src/Omni.Blazor/Components/Data/Scheduler/OmniYearPlannerView.razor) | True | False | False | SchedulerPage |
| OmniYearTimelineView | Data | [Fonte](../src/Omni.Blazor/Components/Data/Scheduler/OmniYearTimelineView.razor) | True | False | False | SchedulerPage |
| OmniYearView | Data | [Fonte](../src/Omni.Blazor/Components/Data/Scheduler/OmniYearView.razor) | True | False | False | SchedulerPage |
| OmniAccordion | Display | [Fonte](../src/Omni.Blazor/Components/Display/OmniAccordion.razor) | True | False | True | AccordionPage |
| OmniAccordionItem | Display | [Fonte](../src/Omni.Blazor/Components/Display/OmniAccordionItem.razor) | True | False | True | AccordionPage |
| OmniAlert | Display | [Fonte](../src/Omni.Blazor/Components/Display/OmniAlert.razor) | True | False | True | AiConversationPage, AlertPage, DataGridBulkSelectionExample, DataGridHierarchyTreeExample, GetStarted, LocalizationCultureCard, VirtualKeyboardPage |
| OmniAvatar | Display | [Fonte](../src/Omni.Blazor/Components/Display/OmniAvatar.razor) | True | False | True | AvatarGroupPage, AvatarPage, BadgeChipPage, Wf02LeftDrawerPersistent, Wf03LeftDrawerResponsive, Wf04ToolBar, Wf07TopBottomBar, Wf10Hybrid, Wf11PdvWorkspace, WireframesPage |
| OmniAvatarGroup | Display | [Fonte](../src/Omni.Blazor/Components/Display/OmniAvatarGroup.razor) | True | False | True | AvatarGroupPage |
| OmniBadge | Display | [Fonte](../src/Omni.Blazor/Components/Display/OmniBadge.razor) | True | False | True | BadgeChipPage, CardPage, DataGridAggregationsExample, DataGridBasicExample, DataGridBulkSelectionExample, DataGridEmptyStateExample, DataGridFilterExample, DataGridFrozenColumnsExample, DataGridGroupingExample, DataGridHierarchyTreeExample, DataGridResizeExample, DataGridServerExample, DataGridVirtualHierarchyExample, DataGridVirtualOrdersExample, KanbanPage, MediaQueryPage, StackPage, SwipeAreaPage, TabsPage, TimelinePage, TreePage, Wf11PdvWorkspace, WireframesPage |
| OmniBarcode | Display | [Fonte](../src/Omni.Blazor/Components/Display/OmniBarcode.razor) | True | False | True | BarcodePage |
| OmniCard | Display | [Fonte](../src/Omni.Blazor/Components/Display/OmniCard.razor) | True | False | True | BentoPage, BreakpointsPage, CardGroupPage, CardPage, ComponentCard, DropZonePage, HiddenPage, Loading, MasonryPage, OverlayPage, ScrollManagerPage, SkeletonPage, ThemePickerPage, UploadPage, Wf01AppBarOnly, Wf02LeftDrawerPersistent, Wf03LeftDrawerResponsive, Wf04ToolBar, Wf05LeftRightDrawer, Wf06DrawerVariants, Wf07TopBottomBar, Wf08Marketing, Wf10Hybrid, Wf11PdvWorkspace |
| OmniCardBody | Display | [Fonte](../src/Omni.Blazor/Components/Display/OmniCardBody.razor) | True | False | True | CardPage |
| OmniCardGroup | Display | [Fonte](../src/Omni.Blazor/Components/Display/OmniCardGroup.razor) | True | False | True | BentoPage, CardGroupPage |
| OmniCardMedia | Display | [Fonte](../src/Omni.Blazor/Components/Display/OmniCardMedia.razor) | True | False | True | CardPage |
| OmniCarousel | Display | [Fonte](../src/Omni.Blazor/Components/Display/OmniCarousel.razor) | True | False | True | CarouselPage |
| OmniCarouselItem | Display | [Fonte](../src/Omni.Blazor/Components/Display/OmniCarouselItem.razor) | True | False | True | CarouselPage |
| OmniChart | Display | [Fonte](../src/Omni.Blazor/Components/Display/OmniChart.razor) | True | False | True | ChartPage, GridPage |
| OmniChip | Display | [Fonte](../src/Omni.Blazor/Components/Display/OmniChip.razor) | True | False | True | BadgeChipPage, BreakpointsPage, DataFormPage, DropZonePage, ExitPromptPage, FormValidationPage, HotkeysPage, StackPage, SwipeAreaPage, Wf05LeftRightDrawer |
| OmniConnectionStatus | Display | [Fonte](../src/Omni.Blazor/Components/Display/OmniConnectionStatus.razor) | False | True | True | ConnectionStatusPage |
| OmniDescriptionItem | Display | [Fonte](../src/Omni.Blazor/Components/Display/OmniDescriptionItem.razor) | True | False | True | DescriptionListPage |
| OmniDescriptionList | Display | [Fonte](../src/Omni.Blazor/Components/Display/OmniDescriptionList.razor) | True | False | True | DescriptionListPage |
| OmniDiffViewer | Display | [Fonte](../src/Omni.Blazor/Components/Display/OmniDiffViewer.razor) | False | True | True | DiffViewerPage, WorkflowDesignerPage |
| OmniDocumentViewer | Display | [Fonte](../src/Omni.Blazor/Components/Display/OmniDocumentViewer.razor) | False | True | True | DocumentViewerPage |
| OmniEmptyState | Display | [Fonte](../src/Omni.Blazor/Components/Display/OmniEmptyState.razor) | True | False | True | EmptyStatePage |
| OmniIcon | Display | [Fonte](../src/Omni.Blazor/Components/Display/OmniIcon.razor) | True | False | True | A11yPage, AuthLayoutPage, BottomSheetPage, CardPage, CommandPalettePage, ComponentCard, ContainerPage, DataGridEmptyStateExample, DataGridHierarchyTreeExample, DataGridVirtualHierarchyExample, DiagramCanvasPage, DropZonePage, FabPage, HotkeysPage, IconsPage, MenuBarPage, ShowcasePage, ShowcaseSection, SpeechToTextPage, ThemePage, ThemePickerPage, TimelinePage, TreePage, UploadPage, Wf11PdvWorkspace, WireframesPage |
| OmniImage | Display | [Fonte](../src/Omni.Blazor/Components/Display/OmniImage.razor) | True | False | True | CarouselPage, ImagePage |
| OmniKbd | Display | [Fonte](../src/Omni.Blazor/Components/Display/OmniKbd.razor) | True | False | True | CardPage, HotkeysPage, KbdPage, SchedulerPage, StackPage, Wf01AppBarOnly, Wf02LeftDrawerPersistent, Wf03LeftDrawerResponsive, Wf04ToolBar, Wf05LeftRightDrawer, Wf06DrawerVariants, Wf07TopBottomBar, Wf08Marketing, Wf10Hybrid, Wf11PdvWorkspace |
| OmniLabel | Display | [Fonte](../src/Omni.Blazor/Components/Display/OmniLabel.razor) | True | False | True | ColorPickerPage, EntityPickerPage, LabelLinkPage, LocalizationPage, SelectionExtrasPage, SignaturePadPage, SliderRatingPage, TagInputPage |
| OmniLink | Display | [Fonte](../src/Omni.Blazor/Components/Display/OmniLink.razor) | True | False | True | LabelLinkPage |
| OmniMarkdown | Display | [Fonte](../src/Omni.Blazor/Components/Display/OmniMarkdown.razor) | True | False | True | MarkdownPage, MessagePage, ThinkingBlockPage |
| OmniNotificationCenter | Display | [Fonte](../src/Omni.Blazor/Components/Display/OmniNotificationCenter.razor) | False | True | True | NotificationCenterPage |
| OmniOptionCard | Display | [Fonte](../src/Omni.Blazor/Components/Display/OmniOptionCard.razor) | True | False | True | OptionCardPage |
| OmniProgress | Display | [Fonte](../src/Omni.Blazor/Components/Display/OmniProgress.razor) | True | False | True | ProgressPage |
| OmniProgressCircular | Display | [Fonte](../src/Omni.Blazor/Components/Display/OmniProgressCircular.razor) | True | False | True | ProgressCircularPage |
| OmniQRCode | Display | [Fonte](../src/Omni.Blazor/Components/Display/OmniQRCode.razor) | True | False | True | QRCodePage |
| OmniResult | Display | [Fonte](../src/Omni.Blazor/Components/Display/OmniResult.razor) | True | False | True | ResultPage |
| OmniSkeleton | Display | [Fonte](../src/Omni.Blazor/Components/Display/OmniSkeleton.razor) | True | False | True | Loading, SkeletonPage |
| OmniSparkline | Display | [Fonte](../src/Omni.Blazor/Components/Display/OmniSparkline.razor) | True | False | True | SparklinePage |
| OmniSpinner | Display | [Fonte](../src/Omni.Blazor/Components/Display/OmniSpinner.razor) | True | False | True | FormValidationPage, Loading, OverlayPage, UploadPage |
| OmniStat | Display | [Fonte](../src/Omni.Blazor/Components/Display/OmniStat.razor) | True | False | True | BentoPage, CardPage, GridPage, SparklinePage, StatGroupPage, StatPage, TabsPage |
| OmniStatGroup | Display | [Fonte](../src/Omni.Blazor/Components/Display/OmniStatGroup.razor) | True | False | True | StatGroupPage |
| OmniStatusBadge | Display | [Fonte](../src/Omni.Blazor/Components/Display/OmniStatusBadge.razor) | True | False | True | DescriptionListPage, Wf04ToolBar, Wf05LeftRightDrawer |
| OmniTimeline | Display | [Fonte](../src/Omni.Blazor/Components/Display/OmniTimeline.razor) | True | False | True | TimelinePage |
| OmniTimelineItem | Display | [Fonte](../src/Omni.Blazor/Components/Display/OmniTimelineItem.razor) | True | False | True | TimelinePage |
| OmniTransferQueue | Display | [Fonte](../src/Omni.Blazor/Components/Display/OmniTransferQueue.razor) | False | True | True | TransferQueuePage |
| OmniCompareValidator | Forms | [Fonte](../src/Omni.Blazor/Components/Forms/Validators/OmniCompareValidator.cs) | False | False | False | FormValidationPage |
| OmniCustomValidator | Forms | [Fonte](../src/Omni.Blazor/Components/Forms/Validators/OmniCustomValidator.cs) | True | False | False | FormValidationPage |
| OmniDataAnnotationValidator | Forms | [Fonte](../src/Omni.Blazor/Components/Forms/Validators/OmniDataAnnotationValidator.cs) | False | False | False | indireto ou ausente |
| OmniDataForm | Forms | [Fonte](../src/Omni.Blazor/Components/Forms/OmniDataForm.razor) | False | True | True | DataFormPage, DataGridFormPage |
| OmniDataFormWizard | Forms | [Fonte](../src/Omni.Blazor/Components/Forms/OmniDataFormWizard.razor) | False | True | True | DataFormWizardPage |
| OmniEmailValidator | Forms | [Fonte](../src/Omni.Blazor/Components/Forms/Validators/OmniEmailValidator.cs) | False | False | False | FormValidationPage |
| OmniForm | Forms | [Fonte](../src/Omni.Blazor/Components/Forms/OmniForm.razor) | True | True | False | FormValidationPage |
| OmniLengthValidator | Forms | [Fonte](../src/Omni.Blazor/Components/Forms/Validators/OmniLengthValidator.cs) | False | False | False | FormValidationPage |
| OmniPropertyGrid | Forms | [Fonte](../src/Omni.Blazor/Components/Forms/OmniPropertyGrid.razor) | True | True | True | PropertyGridPage |
| OmniRangeValidator | Forms | [Fonte](../src/Omni.Blazor/Components/Forms/Validators/OmniRangeValidator.cs) | False | False | False | indireto ou ausente |
| OmniRegexValidator | Forms | [Fonte](../src/Omni.Blazor/Components/Forms/Validators/OmniRegexValidator.cs) | False | False | False | FormValidationPage |
| OmniRequiredValidator | Forms | [Fonte](../src/Omni.Blazor/Components/Forms/Validators/OmniRequiredValidator.cs) | False | False | False | FormValidationPage |
| OmniValidationMessage | Forms | [Fonte](../src/Omni.Blazor/Components/Forms/OmniValidationMessage.razor) | True | False | True | FormValidationPage |
| OmniValidationSummary | Forms | [Fonte](../src/Omni.Blazor/Components/Forms/OmniValidationSummary.razor) | True | False | True | FormValidationPage |
| OmniAutoComplete | Inputs | [Fonte](../src/Omni.Blazor/Components/Inputs/OmniAutoComplete.razor) | False | True | True | SelectPage |
| OmniCalendar | Inputs | [Fonte](../src/Omni.Blazor/Components/Inputs/OmniCalendar.razor) | True | False | True | indireto ou ausente |
| OmniCheckBox | Inputs | [Fonte](../src/Omni.Blazor/Components/Inputs/OmniCheckBox.razor) | True | False | True | ChatPage, CheckSwitchRadioPage, DiffViewerPage, MarkdownPage |
| OmniCheckBoxList | Inputs | [Fonte](../src/Omni.Blazor/Components/Inputs/OmniCheckBoxList.razor) | True | False | True | LabelLinkPage, SelectionExtrasPage |
| OmniColorPicker | Inputs | [Fonte](../src/Omni.Blazor/Components/Inputs/OmniColorPicker.razor) | True | False | True | ColorPickerPage |
| OmniDatePicker | Inputs | [Fonte](../src/Omni.Blazor/Components/Inputs/OmniDatePicker.razor) | True | False | True | AddAppointmentDialog, DatePickerPage, EditAppointmentDialog, LocalizationCultureCard, LocalizationPage |
| OmniDateRangePicker | Inputs | [Fonte](../src/Omni.Blazor/Components/Inputs/OmniDateRangePicker.razor) | True | False | True | DatePickerPage |
| OmniEntityPicker | Inputs | [Fonte](../src/Omni.Blazor/Components/Inputs/OmniEntityPicker.razor) | False | True | True | EntityPickerPage |
| OmniFileUpload | Inputs | [Fonte](../src/Omni.Blazor/Components/Inputs/OmniFileUpload.razor) | False | True | True | AuditRegressionsPage, UploadPage |
| OmniFormField | Inputs | [Fonte](../src/Omni.Blazor/Components/Inputs/OmniFormField.razor) | True | False | True | AccessibleDialogDemo, AccordionPage, ContainerPage, EnterAsTabDialogDemo, ExitPromptPage, FormFieldPage, FormValidationPage, GridPage, HotkeysPage, MaskedPage, PopoverPage, StepperPage, UxMarkersPage |
| OmniListBox | Inputs | [Fonte](../src/Omni.Blazor/Components/Inputs/OmniListBox.razor) | True | False | True | SelectionExtrasPage |
| OmniMaskedTextBox | Inputs | [Fonte](../src/Omni.Blazor/Components/Inputs/OmniMaskedTextBox.razor) | True | False | True | MaskedPage |
| OmniMentionInput | Inputs | [Fonte](../src/Omni.Blazor/Components/Inputs/OmniMentionInput.razor) | False | True | True | MentionInputPage |
| OmniMultiListBox | Inputs | [Fonte](../src/Omni.Blazor/Components/Inputs/OmniMultiListBox.razor) | True | False | True | SelectionExtrasPage |
| OmniMultiSelect | Inputs | [Fonte](../src/Omni.Blazor/Components/Inputs/OmniMultiSelect.razor) | False | True | True | SelectionExtrasPage |
| OmniNumeric | Inputs | [Fonte](../src/Omni.Blazor/Components/Inputs/OmniNumeric.razor) | True | False | True | FormValidationPage, NumericPage |
| OmniPassword | Inputs | [Fonte](../src/Omni.Blazor/Components/Inputs/OmniPassword.razor) | True | False | True | FormFieldPage, FormValidationPage, PasswordStrengthPage, StepperPage, TextBoxPage |
| OmniPasswordStrength | Inputs | [Fonte](../src/Omni.Blazor/Components/Inputs/OmniPasswordStrength.razor) | True | False | True | PasswordStrengthPage |
| OmniPickList | Inputs | [Fonte](../src/Omni.Blazor/Components/Inputs/OmniPickList.razor) | True | False | True | PickListPage |
| OmniQtyStepper | Inputs | [Fonte](../src/Omni.Blazor/Components/Inputs/OmniQtyStepper.razor) | True | False | True | QtyStepperPage |
| OmniRadio | Inputs | [Fonte](../src/Omni.Blazor/Components/Inputs/OmniRadio.razor) | True | False | True | CheckSwitchRadioPage, StepperPage |
| OmniRadioGroup | Inputs | [Fonte](../src/Omni.Blazor/Components/Inputs/OmniRadioGroup.razor) | True | False | True | CheckSwitchRadioPage, StepperPage |
| OmniRating | Inputs | [Fonte](../src/Omni.Blazor/Components/Inputs/OmniRating.razor) | True | False | True | SliderRatingPage |
| OmniRecurrenceEditor | Inputs | [Fonte](../src/Omni.Blazor/Components/Inputs/OmniRecurrenceEditor.razor) | False | True | True | RecurrenceEditorPage |
| OmniSecurityCode | Inputs | [Fonte](../src/Omni.Blazor/Components/Inputs/OmniSecurityCode.razor) | True | False | True | SecurityCodePage |
| OmniSelect | Inputs | [Fonte](../src/Omni.Blazor/Components/Inputs/OmniSelect.razor) | False | True | True | LocalizationPage, SchedulerPage, SelectPage |
| OmniSignaturePad | Inputs | [Fonte](../src/Omni.Blazor/Components/Inputs/OmniSignaturePad.razor) | False | True | True | SignaturePadPage |
| OmniSlider | Inputs | [Fonte](../src/Omni.Blazor/Components/Inputs/OmniSlider.razor) | True | False | True | SchedulerPage, SliderRatingPage |
| OmniSpeechToText | Inputs | [Fonte](../src/Omni.Blazor/Components/Inputs/OmniSpeechToText.razor) | True | False | False | SpeechToTextPage |
| OmniSpeechToTextButton | Inputs | [Fonte](../src/Omni.Blazor/Components/Inputs/OmniSpeechToTextButton.razor) | True | False | False | SpeechToTextPage |
| OmniSwitch | Inputs | [Fonte](../src/Omni.Blazor/Components/Inputs/OmniSwitch.razor) | True | False | True | CheckSwitchRadioPage, HotkeysPage, SchedulerPage, ThemePage, TourPage |
| OmniTagInput | Inputs | [Fonte](../src/Omni.Blazor/Components/Inputs/OmniTagInput.razor) | True | False | True | TagInputPage |
| OmniTextArea | Inputs | [Fonte](../src/Omni.Blazor/Components/Inputs/OmniTextArea.razor) | True | False | True | AccessibleDialogDemo, DiffViewerPage, MarkdownPage, TextBoxPage, UxMarkersPage |
| OmniTextBox | Inputs | [Fonte](../src/Omni.Blazor/Components/Inputs/OmniTextBox.razor) | True | False | True | AccessibleDialogDemo, AccordionPage, AddAppointmentDialog, ContainerPage, DataGridHierarchyTreeExample, EditAppointmentDialog, EnterAsTabDialogDemo, ExitPromptPage, FormFieldPage, FormValidationPage, GridPage, LayoutPage, PopoverPage, StackPage, StepperPage, TextBoxPage, UxMarkersPage, VirtualKeyboardPage |
| OmniTimePicker | Inputs | [Fonte](../src/Omni.Blazor/Components/Inputs/OmniTimePicker.razor) | True | False | True | indireto ou ausente |
| OmniVirtualKeyboard | Inputs | [Fonte](../src/Omni.Blazor/Components/Inputs/OmniVirtualKeyboard.razor) | True | False | True | VirtualKeyboardPage |
| OmniAppBar | Layout | [Fonte](../src/Omni.Blazor/Components/Layout/OmniAppBar.razor) | True | False | True | A11yPage, LayoutPage, ThemePickerPage, Wf01AppBarOnly, Wf02LeftDrawerPersistent, Wf03LeftDrawerResponsive, Wf04ToolBar, Wf05LeftRightDrawer, Wf06DrawerVariants, Wf07TopBottomBar, Wf08Marketing, Wf10Hybrid, Wf11PdvWorkspace, WireframesPage |
| OmniAppearanceToggle | Layout | [Fonte](../src/Omni.Blazor/Components/Layout/OmniAppearanceToggle.razor) | True | False | False | AppearanceTogglePage |
| OmniAuthLayout | Layout | [Fonte](../src/Omni.Blazor/Components/Layout/OmniAuthLayout.razor) | True | False | True | AuthLayoutPage |
| OmniBanner | Layout | [Fonte](../src/Omni.Blazor/Components/Layout/OmniBanner.razor) | True | False | True | BannerPage |
| OmniBento | Layout | [Fonte](../src/Omni.Blazor/Components/Layout/OmniBento.razor) | True | False | True | BentoPage |
| OmniBentoItem | Layout | [Fonte](../src/Omni.Blazor/Components/Layout/OmniBentoItem.razor) | True | False | True | BentoPage |
| OmniBrand | Layout | [Fonte](../src/Omni.Blazor/Components/Layout/OmniBrand.razor) | True | False | True | LayoutPage, ThemePickerPage, Wf01AppBarOnly, Wf02LeftDrawerPersistent, Wf03LeftDrawerResponsive, Wf04ToolBar, Wf05LeftRightDrawer, Wf06DrawerVariants, Wf07TopBottomBar, Wf08Marketing, Wf10Hybrid, Wf11PdvWorkspace, WireframesPage |
| OmniBreakpointProvider | Layout | [Fonte](../src/Omni.Blazor/Components/Layout/OmniBreakpointProvider.razor) | True | False | False | BreakpointsPage |
| OmniCol | Layout | [Fonte](../src/Omni.Blazor/Components/Layout/OmniCol.razor) | True | False | True | ContainerPage, GridPage |
| OmniContainer | Layout | [Fonte](../src/Omni.Blazor/Components/Layout/OmniContainer.razor) | True | False | True | ContainerPage |
| OmniCulturePicker | Layout | [Fonte](../src/Omni.Blazor/Components/Layout/OmniCulturePicker.razor) | True | False | True | CulturePickerPage |
| OmniCultureScope | Layout | [Fonte](../src/Omni.Blazor/Components/Layout/OmniCultureScope.razor) | True | False | True | LocalizationCultureCard, LocalizationPage |
| OmniDrawer | Layout | [Fonte](../src/Omni.Blazor/Components/Layout/OmniDrawer.razor) | True | False | True | LayoutPage, PanelMenuPage, Wf02LeftDrawerPersistent, Wf03LeftDrawerResponsive, Wf05LeftRightDrawer, Wf06DrawerVariants, Wf10Hybrid, Wf11PdvWorkspace, WireframesPage |
| OmniDrawerToggle | Layout | [Fonte](../src/Omni.Blazor/Components/Layout/OmniDrawerToggle.razor) | True | False | True | LayoutPage, Wf03LeftDrawerResponsive, Wf05LeftRightDrawer, Wf06DrawerVariants, Wf10Hybrid, Wf11PdvWorkspace, WireframesPage |
| OmniFooter | Layout | [Fonte](../src/Omni.Blazor/Components/Layout/OmniFooter.razor) | True | False | True | LayoutPage, Wf05LeftRightDrawer, Wf08Marketing, WireframesPage |
| OmniHidden | Layout | [Fonte](../src/Omni.Blazor/Components/Layout/OmniHidden.razor) | True | False | False | HiddenPage |
| OmniLayout | Layout | [Fonte](../src/Omni.Blazor/Components/Layout/OmniLayout.razor) | True | False | True | A11yPage, LayoutPage, Wf01AppBarOnly, Wf02LeftDrawerPersistent, Wf03LeftDrawerResponsive, Wf04ToolBar, Wf05LeftRightDrawer, Wf06DrawerVariants, Wf07TopBottomBar, Wf08Marketing, Wf09KioskFullscreen, Wf10Hybrid, Wf11PdvWorkspace, WireframesPage |
| OmniMain | Layout | [Fonte](../src/Omni.Blazor/Components/Layout/OmniMain.razor) | True | False | True | A11yPage, LayoutPage, Wf01AppBarOnly, Wf02LeftDrawerPersistent, Wf03LeftDrawerResponsive, Wf04ToolBar, Wf05LeftRightDrawer, Wf06DrawerVariants, Wf07TopBottomBar, Wf08Marketing, Wf09KioskFullscreen, Wf10Hybrid, Wf11PdvWorkspace, WireframesPage |
| OmniMasonry | Layout | [Fonte](../src/Omni.Blazor/Components/Layout/OmniMasonry.razor) | True | False | True | MasonryPage |
| OmniMediaQuery | Layout | [Fonte](../src/Omni.Blazor/Components/Layout/OmniMediaQuery.cs) | True | False | False | MediaQueryPage |
| OmniPaneHeader | Layout | [Fonte](../src/Omni.Blazor/Components/Layout/OmniPaneHeader.razor) | True | False | True | Index, LayoutPage, ShowcasePage |
| OmniPaneToolbar | Layout | [Fonte](../src/Omni.Blazor/Components/Layout/OmniPaneToolbar.razor) | True | False | True | LayoutPage |
| OmniParallax | Layout | [Fonte](../src/Omni.Blazor/Components/Layout/OmniParallax.razor) | True | False | True | ParallaxPage |
| OmniParallaxLayer | Layout | [Fonte](../src/Omni.Blazor/Components/Layout/OmniParallaxLayer.razor) | True | False | True | ParallaxPage |
| OmniRow | Layout | [Fonte](../src/Omni.Blazor/Components/Layout/OmniRow.razor) | True | False | True | ContainerPage, GridPage |
| OmniSplitAsideLabel | Layout | [Fonte](../src/Omni.Blazor/Components/Layout/OmniSplitAsideLabel.razor) | True | False | True | LayoutPage |
| OmniSplitView | Layout | [Fonte](../src/Omni.Blazor/Components/Layout/OmniSplitView.razor) | True | False | True | LayoutPage |
| OmniSplitter | Layout | [Fonte](../src/Omni.Blazor/Components/Layout/OmniSplitter.razor) | True | False | True | SplitterPage |
| OmniSplitterPane | Layout | [Fonte](../src/Omni.Blazor/Components/Layout/OmniSplitterPane.razor) | True | False | False | SplitterPage |
| OmniStack | Layout | [Fonte](../src/Omni.Blazor/Components/Layout/OmniStack.razor) | True | False | True | ColorPickerPage, ContainerPage, EnterAsTabDialogDemo, GridPage, LabelLinkPage, MediaQueryPage, OverlayPage, QtyStepperPage, SelectionExtrasPage, SliderRatingPage, SplitToggleButtonPage, SplitterPage, StackPage, SwipeAreaPage, TagInputPage, TourPage, UxMarkersPage |
| OmniSwipeArea | Layout | [Fonte](../src/Omni.Blazor/Components/Layout/OmniSwipeArea.razor) | True | False | True | SwipeAreaPage |
| OmniTheme | Layout | [Fonte](../src/Omni.Blazor/Components/Layout/OmniTheme.razor) | True | False | False | GetStarted |
| OmniThemePicker | Layout | [Fonte](../src/Omni.Blazor/Components/Layout/OmniThemePicker.razor) | True | False | False | ThemePickerPage |
| OmniToolBar | Layout | [Fonte](../src/Omni.Blazor/Components/Layout/OmniToolBar.razor) | True | False | True | Wf04ToolBar, Wf10Hybrid, Wf11PdvWorkspace, WireframesPage |
| OmniEyebrow | Marketing | [Fonte](../src/Omni.Blazor/Components/Marketing/OmniEyebrow.razor) | True | False | True | MarketingPage, Typography |
| OmniHero | Marketing | [Fonte](../src/Omni.Blazor/Components/Marketing/OmniHero.razor) | True | False | True | MarketingPage |
| OmniMosaic | Marketing | [Fonte](../src/Omni.Blazor/Components/Marketing/OmniMosaic.razor) | True | False | True | MarketingPage |
| OmniMosaicCard | Marketing | [Fonte](../src/Omni.Blazor/Components/Marketing/OmniMosaicCard.razor) | True | False | True | MarketingPage |
| OmniBreadcrumb | Navigation | [Fonte](../src/Omni.Blazor/Components/Navigation/OmniBreadcrumb.razor) | True | False | True | BreadcrumbPage |
| OmniExitPrompt | Navigation | [Fonte](../src/Omni.Blazor/Components/Navigation/OmniExitPrompt.razor) | True | False | False | ExitPromptPage |
| OmniGlobalSearch | Navigation | [Fonte](../src/Omni.Blazor/Components/Navigation/OmniGlobalSearch.razor) | False | True | True | GlobalSearchPage |
| OmniHotkey | Navigation | [Fonte](../src/Omni.Blazor/Components/Navigation/OmniHotkey.razor) | True | False | False | HotkeysPage |
| OmniMenuBar | Navigation | [Fonte](../src/Omni.Blazor/Components/Navigation/OmniMenuBar.razor) | True | False | True | MenuBarPage, Wf04ToolBar, Wf10Hybrid, WireframesPage |
| OmniMenuBarItem | Navigation | [Fonte](../src/Omni.Blazor/Components/Navigation/OmniMenuBarItem.razor) | True | False | False | MenuBarPage, Wf04ToolBar, Wf10Hybrid, WireframesPage |
| OmniPagination | Navigation | [Fonte](../src/Omni.Blazor/Components/Navigation/OmniPagination.razor) | True | False | True | PaginationPage |
| OmniPanelMenu | Navigation | [Fonte](../src/Omni.Blazor/Components/Navigation/OmniPanelMenu.razor) | True | False | True | LayoutPage, PanelMenuPage, Wf11PdvWorkspace, WireframesPage |
| OmniPanelMenuItem | Navigation | [Fonte](../src/Omni.Blazor/Components/Navigation/OmniPanelMenuItem.razor) | True | False | True | LayoutPage, PanelMenuPage, Wf02LeftDrawerPersistent, Wf03LeftDrawerResponsive, Wf05LeftRightDrawer, Wf06DrawerVariants, Wf10Hybrid, Wf11PdvWorkspace, WireframesPage |
| OmniPanelMenuSection | Navigation | [Fonte](../src/Omni.Blazor/Components/Navigation/OmniPanelMenuSection.razor) | True | False | False | PanelMenuPage, Wf02LeftDrawerPersistent, Wf03LeftDrawerResponsive, Wf05LeftRightDrawer, Wf06DrawerVariants, Wf10Hybrid, Wf11PdvWorkspace |
| OmniSegmentedControl | Navigation | [Fonte](../src/Omni.Blazor/Components/Navigation/OmniSegmentedControl.razor) | True | False | True | CardPage, NotificationPage, SegmentedPage, TimelinePage, Wf11PdvWorkspace |
| OmniStep | Navigation | [Fonte](../src/Omni.Blazor/Components/Navigation/OmniStep.razor) | True | False | False | StepperPage |
| OmniStepper | Navigation | [Fonte](../src/Omni.Blazor/Components/Navigation/OmniStepper.razor) | True | False | True | StepperPage |
| OmniTabItem | Navigation | [Fonte](../src/Omni.Blazor/Components/Navigation/OmniTabItem.razor) | True | False | False | TabsPage |
| OmniTabs | Navigation | [Fonte](../src/Omni.Blazor/Components/Navigation/OmniTabs.razor) | True | False | True | TabsPage |
| AlertDialog | Overlay | [Fonte](../src/Omni.Blazor/Components/Overlay/AlertDialog.razor) | True | False | False | indireto ou ausente |
| ConfirmDialog | Overlay | [Fonte](../src/Omni.Blazor/Components/Overlay/ConfirmDialog.razor) | True | False | False | indireto ou ausente |
| OmniBottomSheet | Overlay | [Fonte](../src/Omni.Blazor/Components/Overlay/OmniBottomSheet.razor) | True | False | True | BottomSheetPage |
| OmniCommandPalette | Overlay | [Fonte](../src/Omni.Blazor/Components/Overlay/OmniCommandPalette.razor) | True | False | True | CommandPalettePage |
| OmniConfirmPrompt | Overlay | [Fonte](../src/Omni.Blazor/Components/Overlay/OmniConfirmPrompt.razor) | True | False | True | ConfirmPromptPage |
| OmniContextMenuHost | Overlay | [Fonte](../src/Omni.Blazor/Components/Overlay/OmniContextMenuHost.razor) | True | False | False | indireto ou ausente |
| OmniDialogHost | Overlay | [Fonte](../src/Omni.Blazor/Components/Overlay/OmniDialogHost.razor) | True | False | False | indireto ou ausente |
| OmniMenu | Overlay | [Fonte](../src/Omni.Blazor/Components/Overlay/OmniMenu.razor) | True | False | True | PopoverPage |
| OmniMenuItem | Overlay | [Fonte](../src/Omni.Blazor/Components/Overlay/OmniMenuItem.razor) | True | False | True | PopoverPage, SplitToggleButtonPage |
| OmniMenuSeparator | Overlay | [Fonte](../src/Omni.Blazor/Components/Overlay/OmniMenuSeparator.razor) | True | False | True | PopoverPage, SplitToggleButtonPage |
| OmniNotificationHost | Overlay | [Fonte](../src/Omni.Blazor/Components/Overlay/OmniNotificationHost.razor) | True | False | False | indireto ou ausente |
| OmniOverlay | Overlay | [Fonte](../src/Omni.Blazor/Components/Overlay/OmniOverlay.razor) | True | False | True | OverlayPage |
| OmniOverlayHosts | Overlay | [Fonte](../src/Omni.Blazor/Components/Overlay/OmniOverlayHosts.razor) | False | False | False | GetStarted |
| OmniPopover | Overlay | [Fonte](../src/Omni.Blazor/Components/Overlay/OmniPopover.razor) | True | False | True | PopoverPage |
| OmniTooltipHost | Overlay | [Fonte](../src/Omni.Blazor/Components/Overlay/OmniTooltipHost.razor) | True | False | False | indireto ou ausente |
| OmniTour | Overlay | [Fonte](../src/Omni.Blazor/Components/Overlay/OmniTour.razor) | True | False | False | TourPage |
| OmniTourHost | Overlay | [Fonte](../src/Omni.Blazor/Components/Overlay/OmniTourHost.razor) | True | False | False | indireto ou ausente |
| OmniTourStep | Overlay | [Fonte](../src/Omni.Blazor/Components/Overlay/OmniTourStep.razor) | True | False | False | TourPage |
