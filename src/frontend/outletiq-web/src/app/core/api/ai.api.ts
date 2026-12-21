import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { AiAnswerDto } from '../models';

@Injectable({ providedIn: 'root' })
export class AiApi {
  private readonly http = inject(HttpClient);

  ask(question: string): Observable<AiAnswerDto> {
    return this.http.post<AiAnswerDto>('/api/ai/ask', { question });
  }
}
