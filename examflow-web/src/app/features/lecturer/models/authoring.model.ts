export type ApiMaterialType = 'MULTIPLE_CHOICE_EXAM' | 'WORKSHEET' | 'PRACTICE_TEST';
export type ApiPaperSize = 'A4' | 'A5' | 'B5' | 'LETTER';

export interface ApiParsedOption {
  optionOrder: number;
  optionLabel: string;
  content: string;
  isCorrect: boolean;
}

export interface ApiParsedQuestion {
  questionOrder: number;
  questionType: 'SINGLE_CHOICE' | 'MULTIPLE_CHOICE' | 'TEXT_ONLY';
  content: string;
  explanation?: string | null;
  options: ApiParsedOption[];
}

export interface ParsePreviewResponse {
  questionCount: number;
  hasAnswerKey: boolean;
  isValid: boolean;
  warnings: string[];
  questions: ApiParsedQuestion[];
}

export interface SaveExamRequest {
  title: string;
  folderId: number;
  materialType: ApiMaterialType;
  rawSourceText: string;
  defaultPaperSize: ApiPaperSize;
  headerTemplateId: number | null;
  printLayoutPresetId: number | null;
}

export interface ExamAuthoringResponse {
  id: number;
  folderId: number;
  title: string;
  materialType: ApiMaterialType;
  rawSourceText?: string | null;
  sourceFileType: 'TEXT' | 'DOCX' | 'TXT';
  defaultPaperSize: ApiPaperSize;
  headerTemplateId?: number | null;
  printLayoutPresetId?: number | null;
  visibility: 'PRIVATE' | 'PUBLIC';
  answerVisibility: 'NONE' | 'WITH_ANSWERS';
  hasAnswerKey: boolean;
  questionCount: number;
  shareSlug?: string | null;
  qrEnabledOnPrint: boolean;
  createdAt: string;
  updatedAt: string;
  questions: ApiParsedQuestion[];
}

export interface ExportExamPdfRequest {
  paperSize: ApiPaperSize;
  headerTemplateId: number | null;
  printLayoutPresetId: number | null;
  shuffleQuestions: boolean;
  shuffleOptions: boolean;
  variantCount: number;
  includeAnswerKey: boolean;
  qrEnabled: boolean;
}

export interface ShareExamResponse {
  examId: number;
  shareSlug: string;
  sharePath: string;
  qrEnabledOnPrint: boolean;
  qrPngBase64: string;
}

export interface ApiHeaderTemplate {
  id: number;
  name: string;
  schoolName?: string | null;
  departmentName?: string | null;
  subjectLabel?: string | null;
  showStudentFields: boolean;
  customNote?: string | null;
  isDefault: boolean;
  createdAt: string;
  updatedAt: string;
}

export interface SaveHeaderTemplateRequest {
  name: string;
  schoolName?: string | null;
  departmentName?: string | null;
  subjectLabel?: string | null;
  showStudentFields: boolean;
  customNote?: string | null;
  isDefault: boolean;
}

export interface ApiPrintLayoutPreset {
  id: number;
  name: string;
  paperSize: ApiPaperSize;
  columnCount: 1 | 2;
  fontSize: number;
  marginTopMm: number;
  marginBottomMm: number;
  marginLeftMm: number;
  marginRightMm: number;
  answerSpaceLines: number;
  isDefault: boolean;
  createdAt: string;
  updatedAt: string;
}

export interface SavePrintLayoutPresetRequest {
  name: string;
  paperSize: ApiPaperSize;
  columnCount: 1 | 2;
  fontSize: number;
  marginTopMm: number;
  marginBottomMm: number;
  marginLeftMm: number;
  marginRightMm: number;
  answerSpaceLines: number;
  isDefault: boolean;
}

export interface ExportAnswerSheetPdfRequest {
  questionCount: number;
  paperSize: ApiPaperSize;
  headerTemplateId: number | null;
  showIdBoxes: boolean;
}

export interface FolderTreeNode {
  id: number;
  name: string;
  level: number;
  parentId: number | null;
  children?: FolderTreeNode[];
}
