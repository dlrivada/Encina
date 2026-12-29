```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.22 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

WarmupCount=3  

```
| Method                   | Job        | IterationCount | LaunchCount | Mean         | Error        | StdDev     | Ratio  | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------- |----------- |--------------- |------------ |-------------:|-------------:|-----------:|-------:|--------:|-------:|----------:|------------:|
| Mask_SSN                 | Job-YFEFPZ | 10             | Default     |    422.68 ns |     1.949 ns |   1.289 ns |   4.13 |    0.06 | 0.0310 |     520 B |        2.32 |
| Mask_WithRegexPattern    | Job-YFEFPZ | 10             | Default     |    617.56 ns |     4.627 ns |   3.061 ns |   6.04 |    0.09 | 0.0229 |     384 B |        1.71 |
| MaskObject_NoAttributes  | Job-YFEFPZ | 10             | Default     |  3,362.46 ns |    13.142 ns |   8.693 ns |  32.89 |    0.45 | 0.0763 |    1328 B |        5.93 |
| MaskForAudit_SingleField | Job-YFEFPZ | 10             | Default     |  5,947.69 ns |    36.984 ns |  22.008 ns |  58.17 |    0.81 | 0.1526 |    2600 B |       11.61 |
| MaskForAudit_NonGeneric  | Job-YFEFPZ | 10             | Default     |  5,723.88 ns |    29.527 ns |  19.530 ns |  55.98 |    0.77 | 0.1450 |    2440 B |       10.89 |
| MaskForLog_SingleField   | Job-YFEFPZ | 10             | Default     |  5,811.26 ns |    12.879 ns |   7.664 ns |  56.84 |    0.77 | 0.1373 |    2312 B |       10.32 |
| MaskForLog_MultiField    | Job-YFEFPZ | 10             | Default     | 10,726.60 ns |   118.007 ns |  78.054 ns | 104.91 |    1.58 | 0.2594 |    4368 B |       19.50 |
| Mask_CreditCard          | Job-YFEFPZ | 10             | Default     |    515.99 ns |     9.887 ns |   6.540 ns |   5.05 |    0.09 | 0.0324 |     544 B |        2.43 |
| Mask_Email               | Job-YFEFPZ | 10             | Default     |    102.26 ns |     2.182 ns |   1.443 ns |   1.00 |    0.00 | 0.0134 |     224 B |        1.00 |
| MaskObject_MultiField    | Job-YFEFPZ | 10             | Default     | 14,878.64 ns |    53.238 ns |  31.681 ns | 145.52 |    1.97 | 0.3815 |    6400 B |       28.57 |
| MaskObject_SingleField   | Job-YFEFPZ | 10             | Default     |  6,127.90 ns |    38.063 ns |  25.176 ns |  59.94 |    0.84 | 0.1526 |    2600 B |       11.61 |
| Mask_Phone               | Job-YFEFPZ | 10             | Default     |    438.76 ns |     2.451 ns |   1.621 ns |   4.29 |    0.06 | 0.0310 |     520 B |        2.32 |
|                          |            |                |             |              |              |            |        |         |        |           |             |
| Mask_SSN                 | ShortRun   | 3              | 1           |    426.25 ns |     5.658 ns |   0.310 ns |   4.38 |    0.03 | 0.0310 |     520 B |        2.32 |
| Mask_WithRegexPattern    | ShortRun   | 3              | 1           |    602.88 ns |    31.888 ns |   1.748 ns |   6.19 |    0.04 | 0.0229 |     384 B |        1.71 |
| MaskObject_NoAttributes  | ShortRun   | 3              | 1           |  3,344.07 ns |   178.654 ns |   9.793 ns |  34.35 |    0.23 | 0.0763 |    1328 B |        5.93 |
| MaskForAudit_SingleField | ShortRun   | 3              | 1           |  5,996.48 ns |   162.773 ns |   8.922 ns |  61.60 |    0.39 | 0.1526 |    2600 B |       11.61 |
| MaskForAudit_NonGeneric  | ShortRun   | 3              | 1           |  5,824.38 ns |   482.903 ns |  26.470 ns |  59.83 |    0.44 | 0.1450 |    2440 B |       10.89 |
| MaskForLog_SingleField   | ShortRun   | 3              | 1           |  6,017.54 ns |   500.216 ns |  27.419 ns |  61.82 |    0.46 | 0.1373 |    2312 B |       10.32 |
| MaskForLog_MultiField    | ShortRun   | 3              | 1           | 11,015.95 ns | 1,902.473 ns | 104.281 ns | 113.17 |    1.17 | 0.2594 |    4368 B |       19.50 |
| Mask_CreditCard          | ShortRun   | 3              | 1           |    537.02 ns |    12.013 ns |   0.658 ns |   5.52 |    0.04 | 0.0324 |     544 B |        2.43 |
| Mask_Email               | ShortRun   | 3              | 1           |     97.35 ns |    12.831 ns |   0.703 ns |   1.00 |    0.00 | 0.0134 |     224 B |        1.00 |
| MaskObject_MultiField    | ShortRun   | 3              | 1           | 14,923.19 ns | 1,548.657 ns |  84.887 ns | 153.31 |    1.22 | 0.3815 |    6400 B |       28.57 |
| MaskObject_SingleField   | ShortRun   | 3              | 1           |  6,047.48 ns |   110.994 ns |   6.084 ns |  62.13 |    0.39 | 0.1526 |    2600 B |       11.61 |
| Mask_Phone               | ShortRun   | 3              | 1           |    447.50 ns |    58.381 ns |   3.200 ns |   4.60 |    0.04 | 0.0310 |     520 B |        2.32 |
