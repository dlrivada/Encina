```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.28 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

WarmupCount=3  

```
| Method                   | Job        | IterationCount | LaunchCount | Mean         | Error        | StdDev    | Ratio  | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------- |----------- |--------------- |------------ |-------------:|-------------:|----------:|-------:|--------:|-------:|----------:|------------:|
| Mask_SSN                 | Job-YFEFPZ | 10             | Default     |    411.53 ns |     2.586 ns |  1.710 ns |   4.18 |    0.02 | 0.0310 |     520 B |        2.32 |
| Mask_WithRegexPattern    | Job-YFEFPZ | 10             | Default     |    591.58 ns |     6.404 ns |  4.236 ns |   6.01 |    0.04 | 0.0229 |     384 B |        1.71 |
| MaskObject_NoAttributes  | Job-YFEFPZ | 10             | Default     |  3,373.25 ns |    28.738 ns | 19.008 ns |  34.26 |    0.21 | 0.0763 |    1328 B |        5.93 |
| MaskForAudit_SingleField | Job-YFEFPZ | 10             | Default     |  5,825.95 ns |    42.078 ns | 25.040 ns |  59.17 |    0.30 | 0.1526 |    2600 B |       11.61 |
| MaskForAudit_NonGeneric  | Job-YFEFPZ | 10             | Default     |  5,618.32 ns |    30.293 ns | 20.037 ns |  57.06 |    0.26 | 0.1450 |    2440 B |       10.89 |
| MaskForLog_SingleField   | Job-YFEFPZ | 10             | Default     |  5,958.72 ns |    18.470 ns |  9.660 ns |  60.52 |    0.20 | 0.1373 |    2312 B |       10.32 |
| MaskForLog_MultiField    | Job-YFEFPZ | 10             | Default     | 10,892.66 ns |    29.488 ns | 17.548 ns | 110.63 |    0.36 | 0.2594 |    4368 B |       19.50 |
| Mask_CreditCard          | Job-YFEFPZ | 10             | Default     |    502.90 ns |     7.539 ns |  4.487 ns |   5.11 |    0.05 | 0.0324 |     544 B |        2.43 |
| Mask_Email               | Job-YFEFPZ | 10             | Default     |     98.46 ns |     0.507 ns |  0.301 ns |   1.00 |    0.00 | 0.0134 |     224 B |        1.00 |
| MaskObject_MultiField    | Job-YFEFPZ | 10             | Default     | 14,712.11 ns |    68.714 ns | 40.891 ns | 149.42 |    0.59 | 0.3815 |    6400 B |       28.57 |
| MaskObject_SingleField   | Job-YFEFPZ | 10             | Default     |  5,992.07 ns |    48.272 ns | 31.929 ns |  60.86 |    0.36 | 0.1526 |    2600 B |       11.61 |
| Mask_Phone               | Job-YFEFPZ | 10             | Default     |    423.00 ns |     1.215 ns |  0.723 ns |   4.30 |    0.01 | 0.0310 |     520 B |        2.32 |
|                          |            |                |             |              |              |           |        |         |        |           |             |
| Mask_SSN                 | ShortRun   | 3              | 1           |    410.51 ns |    12.330 ns |  0.676 ns |   3.97 |    0.01 | 0.0310 |     520 B |        2.32 |
| Mask_WithRegexPattern    | ShortRun   | 3              | 1           |    617.83 ns |    81.112 ns |  4.446 ns |   5.97 |    0.04 | 0.0229 |     384 B |        1.71 |
| MaskObject_NoAttributes  | ShortRun   | 3              | 1           |  3,382.95 ns |   228.166 ns | 12.507 ns |  32.70 |    0.14 | 0.0763 |    1328 B |        5.93 |
| MaskForAudit_SingleField | ShortRun   | 3              | 1           |  5,793.40 ns |   472.837 ns | 25.918 ns |  55.99 |    0.27 | 0.1526 |    2600 B |       11.61 |
| MaskForAudit_NonGeneric  | ShortRun   | 3              | 1           |  5,801.89 ns |   209.439 ns | 11.480 ns |  56.07 |    0.19 | 0.1450 |    2440 B |       10.89 |
| MaskForLog_SingleField   | ShortRun   | 3              | 1           |  5,890.40 ns |   426.081 ns | 23.355 ns |  56.93 |    0.25 | 0.1373 |    2312 B |       10.32 |
| MaskForLog_MultiField    | ShortRun   | 3              | 1           | 11,104.52 ns |   334.472 ns | 18.334 ns | 107.32 |    0.34 | 0.2594 |    4368 B |       19.50 |
| Mask_CreditCard          | ShortRun   | 3              | 1           |    528.27 ns |    18.190 ns |  0.997 ns |   5.11 |    0.02 | 0.0324 |     544 B |        2.43 |
| Mask_Email               | ShortRun   | 3              | 1           |    103.47 ns |     6.161 ns |  0.338 ns |   1.00 |    0.00 | 0.0134 |     224 B |        1.00 |
| MaskObject_MultiField    | ShortRun   | 3              | 1           | 14,806.98 ns |   399.666 ns | 21.907 ns | 143.11 |    0.44 | 0.3815 |    6400 B |       28.57 |
| MaskObject_SingleField   | ShortRun   | 3              | 1           |  5,895.22 ns |   281.111 ns | 15.409 ns |  56.98 |    0.21 | 0.1526 |    2600 B |       11.61 |
| Mask_Phone               | ShortRun   | 3              | 1           |    527.40 ns | 1,517.054 ns | 83.155 ns |   5.10 |    0.70 | 0.0305 |     520 B |        2.32 |
