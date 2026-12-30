import { DecimalPipe } from '@angular/common';
import { Component, computed, input } from '@angular/core';
import { PartnerSalesDayDto } from '../../api/payment-api-types';

@Component({
  selector: 'app-partner-sales-chart',
  imports: [DecimalPipe],
  templateUrl: './partner-sales-chart.html',
  styleUrl: './partner-sales-chart.scss',
})
export class PartnerSalesChart {
  readonly days = input.required<PartnerSalesDayDto[]>();

  protected readonly scale = computed(() =>
    this.days().reduce((max, day) => Math.max(max, day.salesInEc, day.commissionInEc), 1),
  );
}
