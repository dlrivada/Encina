```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.27 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

WarmupCount=3  

```
| Method                   | Job        | IterationCount | LaunchCount | Mean         | Error        | StdDev     | Ratio  | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------- |----------- |--------------- |------------ |-------------:|-------------:|-----------:|-------:|--------:|-------:|----------:|------------:|
| Mask_SSN                 | Job-YFEFPZ | 10             | Default     |    432.24 ns |     4.544 ns |   2.377 ns |   4.44 |    0.04 | 0.0310 |     520 B |        2.32 |
| Mask_WithRegexPattern    | Job-YFEFPZ | 10             | Default     |    604.33 ns |    11.316 ns |   7.485 ns |   6.20 |    0.09 | 0.0229 |     384 B |        1.71 |
| MaskObject_NoAttributes  | Job-YFEFPZ | 10             | Default     |  3,420.25 ns |    18.047 ns |  11.937 ns |  35.11 |    0.29 | 0.0763 |    1328 B |        5.93 |
| MaskForAudit_SingleField | Job-YFEFPZ | 10             | Default     |  5,804.19 ns |    33.827 ns |  22.375 ns |  59.58 |    0.50 | 0.1526 |    2600 B |       11.61 |
| MaskForAudit_NonGeneric  | Job-YFEFPZ | 10             | Default     |  6,030.81 ns |    21.282 ns |  14.077 ns |  61.90 |    0.48 | 0.1450 |    2440 B |       10.89 |
| MaskForLog_SingleField   | Job-YFEFPZ | 10             | Default     |  5,970.76 ns |    32.865 ns |  19.557 ns |  61.29 |    0.50 | 0.1373 |    2312 B |       10.32 |
| MaskForLog_MultiField    | Job-YFEFPZ | 10             | Default     | 11,102.23 ns |    76.151 ns |  45.316 ns | 113.96 |    0.96 | 0.2594 |    4368 B |       19.50 |
| Mask_CreditCard          | Job-YFEFPZ | 10             | Default     |    511.72 ns |     5.051 ns |   3.006 ns |   5.25 |    0.05 | 0.0324 |     544 B |        2.43 |
| Mask_Email               | Job-YFEFPZ | 10             | Default     |     97.43 ns |     1.296 ns |   0.771 ns |   1.00 |    0.00 | 0.0134 |     224 B |        1.00 |
| MaskObject_MultiField    | Job-YFEFPZ | 10             | Default     | 15,194.22 ns |    66.899 ns |  39.810 ns | 155.96 |    1.23 | 0.3815 |    6400 B |       28.57 |
| MaskObject_SingleField   | Job-YFEFPZ | 10             | Default     |  5,995.96 ns |    34.570 ns |  22.866 ns |  61.55 |    0.51 | 0.1526 |    2600 B |       11.61 |
| Mask_Phone               | Job-YFEFPZ | 10             | Default     |    443.05 ns |     9.171 ns |   6.066 ns |   4.55 |    0.07 | 0.0310 |     520 B |        2.32 |
|                          |            |                |             |              |              |            |        |         |        |           |             |
| Mask_SSN                 | ShortRun   | 3              | 1           |    441.53 ns |    37.484 ns |   2.055 ns |   4.44 |    0.09 | 0.0310 |     520 B |        2.32 |
| Mask_WithRegexPattern    | ShortRun   | 3              | 1           |    616.37 ns |    58.270 ns |   3.194 ns |   6.20 |    0.13 | 0.0229 |     384 B |        1.71 |
| MaskObject_NoAttributes  | ShortRun   | 3              | 1           |  3,422.73 ns |   344.401 ns |  18.878 ns |  34.42 |    0.70 | 0.0763 |    1328 B |        5.93 |
| MaskForAudit_SingleField | ShortRun   | 3              | 1           |  5,952.50 ns |   165.761 ns |   9.086 ns |  59.87 |    1.18 | 0.1526 |    2600 B |       11.61 |
| MaskForAudit_NonGeneric  | ShortRun   | 3              | 1           |  5,773.34 ns |   467.460 ns |  25.623 ns |  58.06 |    1.17 | 0.1450 |    2440 B |       10.89 |
| MaskForLog_SingleField   | ShortRun   | 3              | 1           |  5,992.47 ns |   130.859 ns |   7.173 ns |  60.27 |    1.19 | 0.1373 |    2312 B |       10.32 |
| MaskForLog_MultiField    | ShortRun   | 3              | 1           | 11,085.48 ns | 4,064.370 ns | 222.782 ns | 111.49 |    2.93 | 0.2594 |    4368 B |       19.50 |
| Mask_CreditCard          | ShortRun   | 3              | 1           |    520.09 ns |    56.007 ns |   3.070 ns |   5.23 |    0.11 | 0.0324 |     544 B |        2.43 |
| Mask_Email               | ShortRun   | 3              | 1           |     99.47 ns |    40.846 ns |   2.239 ns |   1.00 |    0.00 | 0.0134 |     224 B |        1.00 |
| MaskObject_MultiField    | ShortRun   | 3              | 1           | 14,858.68 ns |   850.734 ns |  46.632 ns | 149.44 |    2.98 | 0.3815 |    6400 B |       28.57 |
| MaskObject_SingleField   | ShortRun   | 3              | 1           |  6,036.80 ns |   375.219 ns |  20.567 ns |  60.71 |    1.21 | 0.1526 |    2600 B |       11.61 |
| Mask_Phone               | ShortRun   | 3              | 1           |    436.29 ns |    14.402 ns |   0.789 ns |   4.39 |    0.09 | 0.0310 |     520 B |        2.32 |
