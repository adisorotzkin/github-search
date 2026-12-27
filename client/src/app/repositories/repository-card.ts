import { Component, input, output } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatIconModule } from '@angular/material/icon';
import { Repository } from './repository';

/** Shows one repository. It does not save anything itself, so any page can use it. */
@Component({
  selector: 'app-repository-card',
  imports: [MatButtonModule, MatCardModule, MatIconModule],
  templateUrl: './repository-card.html',
  styleUrl: './repository-card.scss',
})
export class RepositoryCard {
  readonly repository = input.required<Repository>();
  readonly isBookmarked = input.required<boolean>();
  readonly bookmarkClick = output();
}
