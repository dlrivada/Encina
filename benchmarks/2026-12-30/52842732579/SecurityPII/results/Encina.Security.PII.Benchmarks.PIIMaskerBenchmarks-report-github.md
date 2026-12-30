```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 3.86GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.15 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                   | Job        | IterationCount | LaunchCount | Mean         | Error        | StdDev     | Ratio  | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------- |----------- |--------------- |------------ |-------------:|-------------:|-----------:|-------:|--------:|-------:|----------:|------------:|
| Mask_SSN                 | Job-YFEFPZ | 10             | Default     |    329.48 ns |     7.351 ns |   4.374 ns |   4.47 |    0.08 | 0.0062 |     520 B |        2.32 |
| Mask_WithRegexPattern    | Job-YFEFPZ | 10             | Default     |    431.99 ns |    11.928 ns |   7.098 ns |   5.87 |    0.12 | 0.0043 |     384 B |        1.71 |
| MaskObject_NoAttributes  | Job-YFEFPZ | 10             | Default     |  2,111.32 ns |     9.973 ns |   5.216 ns |  28.68 |    0.39 | 0.0153 |    1328 B |        5.93 |
| MaskForAudit_SingleField | Job-YFEFPZ | 10             | Default     |  3,845.85 ns |   202.540 ns | 133.967 ns |  52.23 |    1.87 | 0.0305 |    2600 B |       11.61 |
| MaskForAudit_NonGeneric  | Job-YFEFPZ | 10             | Default     |  3,582.12 ns |    54.842 ns |  28.684 ns |  48.65 |    0.74 | 0.0229 |    2440 B |       10.89 |
| MaskForLog_SingleField   | Job-YFEFPZ | 10             | Default     |  3,787.83 ns |   249.186 ns | 164.821 ns |  51.45 |    2.24 | 0.0267 |    2312 B |       10.32 |
| MaskForLog_MultiField    | Job-YFEFPZ | 10             | Default     |  7,633.10 ns |   111.388 ns |  73.676 ns | 103.67 |    1.67 | 0.0458 |    4368 B |       19.50 |
| Mask_CreditCard          | Job-YFEFPZ | 10             | Default     |    378.24 ns |     7.016 ns |   4.175 ns |   5.14 |    0.09 | 0.0062 |     544 B |        2.43 |
| Mask_Email               | Job-YFEFPZ | 10             | Default     |     73.64 ns |     1.548 ns |   1.024 ns |   1.00 |    0.00 | 0.0026 |     224 B |        1.00 |
| MaskObject_MultiField    | Job-YFEFPZ | 10             | Default     | 10,306.20 ns |   673.108 ns | 445.219 ns | 139.98 |    6.06 | 0.0763 |    6400 B |       28.57 |
| MaskObject_SingleField   | Job-YFEFPZ | 10             | Default     |  3,845.59 ns |   306.913 ns | 203.004 ns |  52.23 |    2.72 | 0.0305 |    2600 B |       11.61 |
| Mask_Phone               | Job-YFEFPZ | 10             | Default     |    326.18 ns |     6.339 ns |   3.315 ns |   4.43 |    0.07 | 0.0062 |     520 B |        2.32 |
|                          |            |                |             |              |              |            |        |         |        |           |             |
| Mask_SSN                 | ShortRun   | 3              | 1           |    332.79 ns |    23.951 ns |   1.313 ns |   4.51 |    0.02 | 0.0062 |     520 B |        2.32 |
| Mask_WithRegexPattern    | ShortRun   | 3              | 1           |    434.21 ns |   336.906 ns |  18.467 ns |   5.88 |    0.22 | 0.0043 |     384 B |        1.71 |
| MaskObject_NoAttributes  | ShortRun   | 3              | 1           |  2,390.88 ns |   757.510 ns |  41.522 ns |  32.39 |    0.50 | 0.0153 |    1328 B |        5.93 |
| MaskForAudit_SingleField | ShortRun   | 3              | 1           |  3,709.80 ns | 1,098.237 ns |  60.198 ns |  50.26 |    0.73 | 0.0305 |    2600 B |       11.61 |
| MaskForAudit_NonGeneric  | ShortRun   | 3              | 1           |  3,767.17 ns |    28.404 ns |   1.557 ns |  51.04 |    0.18 | 0.0267 |    2440 B |       10.89 |
| MaskForLog_SingleField   | ShortRun   | 3              | 1           |  3,915.93 ns | 3,949.029 ns | 216.460 ns |  53.05 |    2.55 | 0.0229 |    2312 B |       10.32 |
| MaskForLog_MultiField    | ShortRun   | 3              | 1           |  7,630.02 ns | 1,300.969 ns |  71.311 ns | 103.37 |    0.92 | 0.0458 |    4368 B |       19.50 |
| Mask_CreditCard          | ShortRun   | 3              | 1           |    412.18 ns |   195.213 ns |  10.700 ns |   5.58 |    0.13 | 0.0062 |     544 B |        2.43 |
| Mask_Email               | ShortRun   | 3              | 1           |     73.81 ns |     5.593 ns |   0.307 ns |   1.00 |    0.00 | 0.0026 |     224 B |        1.00 |
| MaskObject_MultiField    | ShortRun   | 3              | 1           | 10,144.34 ns | 1,708.752 ns |  93.662 ns | 137.43 |    1.21 | 0.0763 |    6400 B |       28.57 |
| MaskObject_SingleField   | ShortRun   | 3              | 1           |  3,640.72 ns |   161.728 ns |   8.865 ns |  49.32 |    0.21 | 0.0305 |    2600 B |       11.61 |
| Mask_Phone               | ShortRun   | 3              | 1           |    325.04 ns |    25.215 ns |   1.382 ns |   4.40 |    0.02 | 0.0062 |     520 B |        2.32 |
