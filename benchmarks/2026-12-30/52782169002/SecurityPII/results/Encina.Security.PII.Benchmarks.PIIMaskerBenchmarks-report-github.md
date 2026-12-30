```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.37GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.24 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                   | Job        | IterationCount | LaunchCount | Mean         | Error        | StdDev     | Ratio  | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------- |----------- |--------------- |------------ |-------------:|-------------:|-----------:|-------:|--------:|-------:|----------:|------------:|
| Mask_SSN                 | Job-YFEFPZ | 10             | Default     |    341.63 ns |     6.599 ns |   4.365 ns |   4.34 |    0.07 | 0.0310 |     520 B |        2.32 |
| Mask_WithRegexPattern    | Job-YFEFPZ | 10             | Default     |    485.88 ns |    12.336 ns |   8.159 ns |   6.18 |    0.12 | 0.0229 |     384 B |        1.71 |
| MaskObject_NoAttributes  | Job-YFEFPZ | 10             | Default     |  2,599.14 ns |   119.048 ns |  78.743 ns |  33.03 |    1.04 | 0.0763 |    1328 B |        5.93 |
| MaskForAudit_SingleField | Job-YFEFPZ | 10             | Default     |  4,434.46 ns |   129.336 ns |  85.548 ns |  56.36 |    1.24 | 0.1526 |    2600 B |       11.61 |
| MaskForAudit_NonGeneric  | Job-YFEFPZ | 10             | Default     |  4,292.53 ns |   155.924 ns | 103.134 ns |  54.56 |    1.42 | 0.1450 |    2440 B |       10.89 |
| MaskForLog_SingleField   | Job-YFEFPZ | 10             | Default     |  4,343.35 ns |   178.508 ns | 118.072 ns |  55.20 |    1.58 | 0.1373 |    2312 B |       10.32 |
| MaskForLog_MultiField    | Job-YFEFPZ | 10             | Default     |  8,140.48 ns |   173.877 ns | 115.009 ns | 103.47 |    1.88 | 0.2594 |    4368 B |       19.50 |
| Mask_CreditCard          | Job-YFEFPZ | 10             | Default     |    438.83 ns |     8.795 ns |   5.818 ns |   5.58 |    0.10 | 0.0324 |     544 B |        2.43 |
| Mask_Email               | Job-YFEFPZ | 10             | Default     |     78.69 ns |     1.666 ns |   0.991 ns |   1.00 |    0.00 | 0.0134 |     224 B |        1.00 |
| MaskObject_MultiField    | Job-YFEFPZ | 10             | Default     | 11,380.19 ns |   344.811 ns | 228.071 ns | 144.64 |    3.28 | 0.3815 |    6400 B |       28.57 |
| MaskObject_SingleField   | Job-YFEFPZ | 10             | Default     |  4,478.65 ns |   101.119 ns |  66.884 ns |  56.92 |    1.07 | 0.1526 |    2600 B |       11.61 |
| Mask_Phone               | Job-YFEFPZ | 10             | Default     |    367.10 ns |     6.231 ns |   4.121 ns |   4.67 |    0.08 | 0.0310 |     520 B |        2.32 |
|                          |            |                |             |              |              |            |        |         |        |           |             |
| Mask_SSN                 | ShortRun   | 3              | 1           |    364.11 ns |    93.381 ns |   5.119 ns |   4.72 |    0.07 | 0.0310 |     520 B |        2.32 |
| Mask_WithRegexPattern    | ShortRun   | 3              | 1           |    480.47 ns |   166.214 ns |   9.111 ns |   6.23 |    0.12 | 0.0229 |     384 B |        1.71 |
| MaskObject_NoAttributes  | ShortRun   | 3              | 1           |  2,592.80 ns |   532.872 ns |  29.208 ns |  33.64 |    0.44 | 0.0763 |    1328 B |        5.93 |
| MaskForAudit_SingleField | ShortRun   | 3              | 1           |  4,378.16 ns |   653.641 ns |  35.828 ns |  56.81 |    0.63 | 0.1526 |    2600 B |       11.61 |
| MaskForAudit_NonGeneric  | ShortRun   | 3              | 1           |  4,395.42 ns |   635.649 ns |  34.842 ns |  57.04 |    0.63 | 0.1450 |    2440 B |       10.89 |
| MaskForLog_SingleField   | ShortRun   | 3              | 1           |  4,528.67 ns |   666.989 ns |  36.560 ns |  58.76 |    0.65 | 0.1373 |    2312 B |       10.32 |
| MaskForLog_MultiField    | ShortRun   | 3              | 1           |  7,992.10 ns | 2,747.887 ns | 150.621 ns | 103.71 |    1.91 | 0.2594 |    4368 B |       19.50 |
| Mask_CreditCard          | ShortRun   | 3              | 1           |    456.11 ns |   257.101 ns |  14.093 ns |   5.92 |    0.17 | 0.0324 |     544 B |        2.43 |
| Mask_Email               | ShortRun   | 3              | 1           |     77.07 ns |    13.989 ns |   0.767 ns |   1.00 |    0.00 | 0.0134 |     224 B |        1.00 |
| MaskObject_MultiField    | ShortRun   | 3              | 1           | 11,581.20 ns |   688.143 ns |  37.719 ns | 150.28 |    1.36 | 0.3815 |    6400 B |       28.57 |
| MaskObject_SingleField   | ShortRun   | 3              | 1           |  4,656.91 ns | 1,949.939 ns | 106.883 ns |  60.43 |    1.31 | 0.1526 |    2600 B |       11.61 |
| Mask_Phone               | ShortRun   | 3              | 1           |    376.80 ns |    64.620 ns |   3.542 ns |   4.89 |    0.06 | 0.0310 |     520 B |        2.32 |
