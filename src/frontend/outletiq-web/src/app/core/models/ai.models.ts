export interface AiChartHint {
  type: 'bar' | 'line';
  labelColumn: string;
  valueColumn: string;
}

export interface AiAnswerDto {
  question: string;
  answer: string;
  sql: string;
  columns: string[];
  rows: (string | number | null)[][];
  chart?: AiChartHint;
}
