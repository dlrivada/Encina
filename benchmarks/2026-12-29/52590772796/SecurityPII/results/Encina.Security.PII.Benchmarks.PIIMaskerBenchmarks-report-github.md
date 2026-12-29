```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 4.09GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.12 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                   | Job        | IterationCount | LaunchCount | Mean        | Error        | StdDev     | Ratio  | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------- |----------- |--------------- |------------ |------------:|-------------:|-----------:|-------:|--------:|-------:|----------:|------------:|
| Mask_SSN                 | Job-YFEFPZ | 10             | Default     |   275.66 ns |     2.049 ns |   1.355 ns |   4.42 |    0.02 | 0.0062 |     520 B |        2.32 |
| Mask_WithRegexPattern    | Job-YFEFPZ | 10             | Default     |   409.89 ns |    43.056 ns |  28.479 ns |   6.58 |    0.44 | 0.0043 |     384 B |        1.71 |
| MaskObject_NoAttributes  | Job-YFEFPZ | 10             | Default     | 1,535.75 ns |    24.397 ns |  14.518 ns |  24.64 |    0.23 | 0.0114 |    1008 B |        4.50 |
| MaskForAudit_SingleField | Job-YFEFPZ | 10             | Default     | 2,714.33 ns |    30.641 ns |  18.234 ns |  43.55 |    0.30 | 0.0267 |    2400 B |       10.71 |
| MaskForAudit_NonGeneric  | Job-YFEFPZ | 10             | Default     | 2,624.77 ns |    10.416 ns |   6.889 ns |  42.11 |    0.15 | 0.0267 |    2240 B |       10.00 |
| MaskForLog_SingleField   | Job-YFEFPZ | 10             | Default     | 2,706.97 ns |    35.250 ns |  23.316 ns |  43.43 |    0.38 | 0.0229 |    2144 B |        9.57 |
| MaskForLog_MultiField    | Job-YFEFPZ | 10             | Default     | 5,346.64 ns |    78.698 ns |  52.054 ns |  85.78 |    0.83 | 0.0458 |    4248 B |       18.96 |
| Mask_CreditCard          | Job-YFEFPZ | 10             | Default     |   354.97 ns |     5.654 ns |   3.739 ns |   5.70 |    0.06 | 0.0062 |     544 B |        2.43 |
| Mask_Email               | Job-YFEFPZ | 10             | Default     |    62.33 ns |     0.265 ns |   0.175 ns |   1.00 |    0.00 | 0.0026 |     224 B |        1.00 |
| MaskObject_MultiField    | Job-YFEFPZ | 10             | Default     | 7,070.51 ns |    15.724 ns |  10.400 ns | 113.44 |    0.34 | 0.0687 |    6248 B |       27.89 |
| MaskObject_SingleField   | Job-YFEFPZ | 10             | Default     | 2,769.66 ns |    45.855 ns |  30.331 ns |  44.44 |    0.48 | 0.0267 |    2400 B |       10.71 |
| Mask_Phone               | Job-YFEFPZ | 10             | Default     |   311.37 ns |    31.041 ns |  20.532 ns |   5.00 |    0.31 | 0.0062 |     520 B |        2.32 |
|                          |            |                |             |             |              |            |        |         |        |           |             |
| Mask_SSN                 | ShortRun   | 3              | 1           |   280.40 ns |    30.248 ns |   1.658 ns |   4.44 |    0.04 | 0.0062 |     520 B |        2.32 |
| Mask_WithRegexPattern    | ShortRun   | 3              | 1           |   388.85 ns |    98.646 ns |   5.407 ns |   6.16 |    0.09 | 0.0043 |     384 B |        1.71 |
| MaskObject_NoAttributes  | ShortRun   | 3              | 1           | 1,589.47 ns |    78.907 ns |   4.325 ns |  25.19 |    0.20 | 0.0114 |    1008 B |        4.50 |
| MaskForAudit_SingleField | ShortRun   | 3              | 1           | 2,984.89 ns | 4,683.885 ns | 256.740 ns |  47.31 |    3.54 | 0.0267 |    2400 B |       10.71 |
| MaskForAudit_NonGeneric  | ShortRun   | 3              | 1           | 2,671.97 ns |    34.790 ns |   1.907 ns |  42.35 |    0.33 | 0.0267 |    2240 B |       10.00 |
| MaskForLog_SingleField   | ShortRun   | 3              | 1           | 2,836.66 ns |   212.409 ns |  11.643 ns |  44.96 |    0.38 | 0.0229 |    2144 B |        9.57 |
| MaskForLog_MultiField    | ShortRun   | 3              | 1           | 5,553.15 ns | 4,202.683 ns | 230.363 ns |  88.01 |    3.23 | 0.0458 |    4248 B |       18.96 |
| Mask_CreditCard          | ShortRun   | 3              | 1           |   338.21 ns |     4.975 ns |   0.273 ns |   5.36 |    0.04 | 0.0062 |     544 B |        2.43 |
| Mask_Email               | ShortRun   | 3              | 1           |    63.10 ns |    10.178 ns |   0.558 ns |   1.00 |    0.00 | 0.0026 |     224 B |        1.00 |
| MaskObject_MultiField    | ShortRun   | 3              | 1           | 7,080.20 ns |   257.730 ns |  14.127 ns | 112.22 |    0.88 | 0.0687 |    6248 B |       27.89 |
| MaskObject_SingleField   | ShortRun   | 3              | 1           | 2,786.36 ns |   922.444 ns |  50.562 ns |  44.16 |    0.77 | 0.0267 |    2400 B |       10.71 |
| Mask_Phone               | ShortRun   | 3              | 1           |   298.33 ns |    69.157 ns |   3.791 ns |   4.73 |    0.06 | 0.0062 |     520 B |        2.32 |
