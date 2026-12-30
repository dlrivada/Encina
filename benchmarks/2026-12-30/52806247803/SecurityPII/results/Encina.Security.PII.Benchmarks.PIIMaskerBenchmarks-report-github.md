```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.22GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.26 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

WarmupCount=3  

```
| Method                   | Job        | IterationCount | LaunchCount | Mean         | Error        | StdDev    | Ratio  | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------- |----------- |--------------- |------------ |-------------:|-------------:|----------:|-------:|--------:|-------:|----------:|------------:|
| Mask_SSN                 | Job-YFEFPZ | 10             | Default     |    413.78 ns |     3.639 ns |  2.407 ns |   4.31 |    0.03 | 0.0310 |     520 B |        2.32 |
| Mask_WithRegexPattern    | Job-YFEFPZ | 10             | Default     |    596.16 ns |     6.714 ns |  4.441 ns |   6.21 |    0.05 | 0.0229 |     384 B |        1.71 |
| MaskObject_NoAttributes  | Job-YFEFPZ | 10             | Default     |  3,498.75 ns |    13.748 ns |  8.181 ns |  36.47 |    0.18 | 0.0763 |    1328 B |        5.93 |
| MaskForAudit_SingleField | Job-YFEFPZ | 10             | Default     |  5,789.86 ns |    31.991 ns | 21.160 ns |  60.35 |    0.33 | 0.1526 |    2600 B |       11.61 |
| MaskForAudit_NonGeneric  | Job-YFEFPZ | 10             | Default     |  5,685.04 ns |    56.189 ns | 33.437 ns |  59.26 |    0.42 | 0.1450 |    2440 B |       10.89 |
| MaskForLog_SingleField   | Job-YFEFPZ | 10             | Default     |  5,806.95 ns |    29.070 ns | 19.228 ns |  60.53 |    0.32 | 0.1373 |    2312 B |       10.32 |
| MaskForLog_MultiField    | Job-YFEFPZ | 10             | Default     | 10,706.24 ns |    45.587 ns | 30.153 ns | 111.60 |    0.56 | 0.2594 |    4368 B |       19.50 |
| Mask_CreditCard          | Job-YFEFPZ | 10             | Default     |    510.21 ns |     6.191 ns |  4.095 ns |   5.32 |    0.05 | 0.0324 |     544 B |        2.43 |
| Mask_Email               | Job-YFEFPZ | 10             | Default     |     95.94 ns |     0.649 ns |  0.429 ns |   1.00 |    0.00 | 0.0134 |     224 B |        1.00 |
| MaskObject_MultiField    | Job-YFEFPZ | 10             | Default     | 14,833.94 ns |   123.235 ns | 81.512 ns | 154.62 |    1.05 | 0.3815 |    6400 B |       28.57 |
| MaskObject_SingleField   | Job-YFEFPZ | 10             | Default     |  5,892.73 ns |    24.298 ns | 14.459 ns |  61.42 |    0.30 | 0.1526 |    2600 B |       11.61 |
| Mask_Phone               | Job-YFEFPZ | 10             | Default     |    429.86 ns |     2.829 ns |  1.871 ns |   4.48 |    0.03 | 0.0310 |     520 B |        2.32 |
|                          |            |                |             |              |              |           |        |         |        |           |             |
| Mask_SSN                 | ShortRun   | 3              | 1           |    425.20 ns |    93.353 ns |  5.117 ns |   4.14 |    0.10 | 0.0310 |     520 B |        2.32 |
| Mask_WithRegexPattern    | ShortRun   | 3              | 1           |    621.10 ns |    60.506 ns |  3.317 ns |   6.05 |    0.13 | 0.0229 |     384 B |        1.71 |
| MaskObject_NoAttributes  | ShortRun   | 3              | 1           |  3,257.99 ns |   511.975 ns | 28.063 ns |  31.72 |    0.73 | 0.0763 |    1328 B |        5.93 |
| MaskForAudit_SingleField | ShortRun   | 3              | 1           |  5,774.16 ns |   815.035 ns | 44.675 ns |  56.21 |    1.28 | 0.1526 |    2600 B |       11.61 |
| MaskForAudit_NonGeneric  | ShortRun   | 3              | 1           |  5,683.12 ns | 1,065.068 ns | 58.380 ns |  55.32 |    1.30 | 0.1450 |    2440 B |       10.89 |
| MaskForLog_SingleField   | ShortRun   | 3              | 1           |  5,901.67 ns |   608.264 ns | 33.341 ns |  57.45 |    1.28 | 0.1373 |    2312 B |       10.32 |
| MaskForLog_MultiField    | ShortRun   | 3              | 1           | 10,929.56 ns |   697.198 ns | 38.216 ns | 106.39 |    2.34 | 0.2594 |    4368 B |       19.50 |
| Mask_CreditCard          | ShortRun   | 3              | 1           |    545.15 ns |    53.766 ns |  2.947 ns |   5.31 |    0.12 | 0.0324 |     544 B |        2.43 |
| Mask_Email               | ShortRun   | 3              | 1           |    102.77 ns |    47.717 ns |  2.616 ns |   1.00 |    0.00 | 0.0134 |     224 B |        1.00 |
| MaskObject_MultiField    | ShortRun   | 3              | 1           | 14,917.91 ns |   481.633 ns | 26.400 ns | 145.22 |    3.17 | 0.3815 |    6400 B |       28.57 |
| MaskObject_SingleField   | ShortRun   | 3              | 1           |  5,928.60 ns |   113.894 ns |  6.243 ns |  57.71 |    1.26 | 0.1526 |    2600 B |       11.61 |
| Mask_Phone               | ShortRun   | 3              | 1           |    435.98 ns |   141.324 ns |  7.746 ns |   4.24 |    0.11 | 0.0310 |     520 B |        2.32 |
