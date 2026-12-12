# DataGridHierarchy · ShortRun em processo

| Method               | RowCount | Mean      | Error      | StdDev    | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|--------------------- |--------- |----------:|-----------:|----------:|------:|--------:|--------:|-------:|----------:|------------:|
| FlatRows             | 100      |  7.362 us |  0.7514 us | 0.0412 us |  1.00 |    0.01 |  1.6785 | 0.0763 |   20.7 KB |        1.00 |
| TreeCollapsed        | 100      |  1.180 us |  1.8135 us | 0.0994 us |  0.16 |    0.01 |  0.2632 | 0.0019 |   3.24 KB |        0.16 |
| TreeFullyExpanded    | 100      |  1.860 us |  1.6983 us | 0.0931 us |  0.25 |    0.01 |  0.3395 |      - |    4.2 KB |        0.20 |
| RebuildOnItemsChange | 100      |  2.441 us |  0.3144 us | 0.0172 us |  0.33 |    0.00 |  0.4539 | 0.0038 |   5.59 KB |        0.27 |
|                      |          |           |            |           |       |         |         |        |           |             |
| FlatRows             | 1000     | 43.562 us | 44.2785 us | 2.4271 us |  1.00 |    0.07 | 14.3433 | 3.2959 | 176.17 KB |        1.00 |
| TreeCollapsed        | 1000     |  4.821 us |  5.5503 us | 0.3042 us |  0.11 |    0.01 |  1.6861 | 0.0763 |   20.7 KB |        0.12 |
| TreeFullyExpanded    | 1000     | 44.144 us | 41.3173 us | 2.2647 us |  1.02 |    0.07 | 10.7422 | 2.1362 | 132.46 KB |        0.75 |
| RebuildOnItemsChange | 1000     | 74.645 us | 27.0856 us | 1.4847 us |  1.72 |    0.09 | 15.5029 | 3.7842 | 190.69 KB |        1.08 |
