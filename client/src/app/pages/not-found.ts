import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';
@Component({
  selector: 'app-not-found',
  imports: [RouterLink],
  template: `<div class="workspace empty">
    <h1>Страница не найдена</h1>
    <a class="button" routerLink="/checks">К проверкам</a>
  </div>`,
})
export class NotFound {}
