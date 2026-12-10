import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';

@Component({
  selector: 'ef-forbidden-page',
  standalone: true,
  imports: [RouterLink],
  templateUrl: './forbidden.html',
  styleUrl: './forbidden.css',
})
export class ForbiddenPage {}
