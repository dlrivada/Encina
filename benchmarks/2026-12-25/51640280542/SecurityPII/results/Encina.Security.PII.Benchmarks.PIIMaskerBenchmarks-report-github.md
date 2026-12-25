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
| Mask_SSN                 | Job-YFEFPZ | 10             | Default     |    422.88 ns |     3.716 ns |   2.458 ns |   4.27 |    0.03 | 0.0310 |     520 B |        2.32 |
| Mask_WithRegexPattern    | Job-YFEFPZ | 10             | Default     |    629.54 ns |     4.546 ns |   2.378 ns |   6.35 |    0.03 | 0.0229 |     384 B |        1.71 |
| MaskObject_NoAttributes  | Job-YFEFPZ | 10             | Default     |  2,687.79 ns |    27.178 ns |  17.976 ns |  27.12 |    0.21 | 0.0572 |    1008 B |        4.50 |
| MaskForAudit_SingleField | Job-YFEFPZ | 10             | Default     |  5,168.10 ns |    41.843 ns |  24.900 ns |  52.15 |    0.32 | 0.1373 |    2400 B |       10.71 |
| MaskForAudit_NonGeneric  | Job-YFEFPZ | 10             | Default     |  4,999.70 ns |    34.332 ns |  22.708 ns |  50.45 |    0.30 | 0.1297 |    2240 B |       10.00 |
| MaskForLog_SingleField   | Job-YFEFPZ | 10             | Default     |  5,063.85 ns |    18.714 ns |  12.378 ns |  51.10 |    0.24 | 0.1221 |    2144 B |        9.57 |
| MaskForLog_MultiField    | Job-YFEFPZ | 10             | Default     |  9,022.84 ns |    97.861 ns |  51.183 ns |  91.05 |    0.61 | 0.2441 |    4248 B |       18.96 |
| Mask_CreditCard          | Job-YFEFPZ | 10             | Default     |    513.85 ns |     4.566 ns |   3.020 ns |   5.19 |    0.04 | 0.0324 |     544 B |        2.43 |
| Mask_Email               | Job-YFEFPZ | 10             | Default     |     99.10 ns |     0.639 ns |   0.423 ns |   1.00 |    0.00 | 0.0134 |     224 B |        1.00 |
| MaskObject_MultiField    | Job-YFEFPZ | 10             | Default     | 12,188.42 ns |   274.469 ns | 181.544 ns | 123.00 |    1.82 | 0.3662 |    6248 B |       27.89 |
| MaskObject_SingleField   | Job-YFEFPZ | 10             | Default     |  5,230.91 ns |    22.533 ns |  11.785 ns |  52.79 |    0.24 | 0.1373 |    2400 B |       10.71 |
| Mask_Phone               | Job-YFEFPZ | 10             | Default     |    424.17 ns |     6.569 ns |   4.345 ns |   4.28 |    0.05 | 0.0310 |     520 B |        2.32 |
|                          |            |                |             |              |              |            |        |         |        |           |             |
| Mask_SSN                 | ShortRun   | 3              | 1           |    426.55 ns |    26.106 ns |   1.431 ns |   4.35 |    0.02 | 0.0310 |     520 B |        2.32 |
| Mask_WithRegexPattern    | ShortRun   | 3              | 1           |    617.70 ns |    26.500 ns |   1.453 ns |   6.29 |    0.02 | 0.0229 |     384 B |        1.71 |
| MaskObject_NoAttributes  | ShortRun   | 3              | 1           |  2,662.42 ns |   218.424 ns |  11.973 ns |  27.13 |    0.14 | 0.0572 |    1008 B |        4.50 |
| MaskForAudit_SingleField | ShortRun   | 3              | 1           |  5,030.19 ns |   712.841 ns |  39.073 ns |  51.25 |    0.39 | 0.1373 |    2400 B |       10.71 |
| MaskForAudit_NonGeneric  | ShortRun   | 3              | 1           |  4,887.18 ns |   418.463 ns |  22.937 ns |  49.80 |    0.26 | 0.1297 |    2240 B |       10.00 |
| MaskForLog_SingleField   | ShortRun   | 3              | 1           |  5,158.24 ns | 1,836.583 ns | 100.669 ns |  52.56 |    0.91 | 0.1221 |    2144 B |        9.57 |
| MaskForLog_MultiField    | ShortRun   | 3              | 1           |  8,894.87 ns |   275.356 ns |  15.093 ns |  90.63 |    0.33 | 0.2441 |    4248 B |       18.96 |
| Mask_CreditCard          | ShortRun   | 3              | 1           |    516.40 ns |    25.337 ns |   1.389 ns |   5.26 |    0.02 | 0.0324 |     544 B |        2.43 |
| Mask_Email               | ShortRun   | 3              | 1           |     98.15 ns |     6.950 ns |   0.381 ns |   1.00 |    0.00 | 0.0134 |     224 B |        1.00 |
| MaskObject_MultiField    | ShortRun   | 3              | 1           | 12,128.93 ns |   442.361 ns |  24.247 ns | 123.58 |    0.47 | 0.3662 |    6248 B |       27.89 |
| MaskObject_SingleField   | ShortRun   | 3              | 1           |  5,038.00 ns |   474.435 ns |  26.005 ns |  51.33 |    0.29 | 0.1373 |    2400 B |       10.71 |
| Mask_Phone               | ShortRun   | 3              | 1           |    434.25 ns |    33.795 ns |   1.852 ns |   4.42 |    0.02 | 0.0310 |     520 B |        2.32 |
