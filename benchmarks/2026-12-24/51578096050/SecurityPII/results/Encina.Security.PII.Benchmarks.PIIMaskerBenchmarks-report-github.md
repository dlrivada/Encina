```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.04GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.28 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                   | Job        | IterationCount | LaunchCount | Mean        | Error      | StdDev    | Ratio  | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------- |----------- |--------------- |------------ |------------:|-----------:|----------:|-------:|--------:|-------:|----------:|------------:|
| Mask_SSN                 | Job-YFEFPZ | 10             | Default     |   315.39 ns |   1.559 ns |  1.031 ns |   4.42 |    0.03 | 0.0062 |     520 B |        2.32 |
| Mask_WithRegexPattern    | Job-YFEFPZ | 10             | Default     |   430.94 ns |   1.894 ns |  1.253 ns |   6.04 |    0.05 | 0.0043 |     384 B |        1.71 |
| MaskObject_NoAttributes  | Job-YFEFPZ | 10             | Default     | 1,714.38 ns |   7.152 ns |  4.731 ns |  24.04 |    0.18 | 0.0114 |    1008 B |        4.50 |
| MaskForAudit_SingleField | Job-YFEFPZ | 10             | Default     | 2,985.50 ns |  10.248 ns |  6.098 ns |  41.87 |    0.31 | 0.0267 |    2400 B |       10.71 |
| MaskForAudit_NonGeneric  | Job-YFEFPZ | 10             | Default     | 2,945.34 ns |  12.913 ns |  8.541 ns |  41.31 |    0.32 | 0.0267 |    2240 B |       10.00 |
| MaskForLog_SingleField   | Job-YFEFPZ | 10             | Default     | 2,997.10 ns |  32.345 ns | 21.394 ns |  42.03 |    0.41 | 0.0229 |    2144 B |        9.57 |
| MaskForLog_MultiField    | Job-YFEFPZ | 10             | Default     | 5,833.70 ns |  30.036 ns | 19.867 ns |  81.81 |    0.64 | 0.0458 |    4248 B |       18.96 |
| Mask_CreditCard          | Job-YFEFPZ | 10             | Default     |   386.03 ns |   2.200 ns |  1.455 ns |   5.41 |    0.04 | 0.0062 |     544 B |        2.43 |
| Mask_Email               | Job-YFEFPZ | 10             | Default     |    71.31 ns |   0.897 ns |  0.534 ns |   1.00 |    0.00 | 0.0026 |     224 B |        1.00 |
| MaskObject_MultiField    | Job-YFEFPZ | 10             | Default     | 7,965.20 ns |  37.001 ns | 24.474 ns | 111.71 |    0.86 | 0.0610 |    6248 B |       27.89 |
| MaskObject_SingleField   | Job-YFEFPZ | 10             | Default     | 3,023.08 ns |  52.455 ns | 34.696 ns |  42.40 |    0.55 | 0.0267 |    2400 B |       10.71 |
| Mask_Phone               | Job-YFEFPZ | 10             | Default     |   314.56 ns |   4.943 ns |  3.270 ns |   4.41 |    0.05 | 0.0062 |     520 B |        2.32 |
|                          |            |                |             |             |            |           |        |         |        |           |             |
| Mask_SSN                 | ShortRun   | 3              | 1           |   320.19 ns |  26.479 ns |  1.451 ns |   4.37 |    0.04 | 0.0062 |     520 B |        2.32 |
| Mask_WithRegexPattern    | ShortRun   | 3              | 1           |   428.88 ns |  12.507 ns |  0.686 ns |   5.86 |    0.05 | 0.0043 |     384 B |        1.71 |
| MaskObject_NoAttributes  | ShortRun   | 3              | 1           | 1,680.94 ns | 221.487 ns | 12.140 ns |  22.96 |    0.24 | 0.0114 |    1008 B |        4.50 |
| MaskForAudit_SingleField | ShortRun   | 3              | 1           | 3,035.30 ns | 280.101 ns | 15.353 ns |  41.45 |    0.39 | 0.0267 |    2400 B |       10.71 |
| MaskForAudit_NonGeneric  | ShortRun   | 3              | 1           | 2,951.73 ns | 230.550 ns | 12.637 ns |  40.31 |    0.37 | 0.0267 |    2240 B |       10.00 |
| MaskForLog_SingleField   | ShortRun   | 3              | 1           | 3,066.87 ns |  21.296 ns |  1.167 ns |  41.89 |    0.35 | 0.0229 |    2144 B |        9.57 |
| MaskForLog_MultiField    | ShortRun   | 3              | 1           | 5,844.07 ns | 241.124 ns | 13.217 ns |  79.81 |    0.69 | 0.0458 |    4248 B |       18.96 |
| Mask_CreditCard          | ShortRun   | 3              | 1           |   385.26 ns |  11.924 ns |  0.654 ns |   5.26 |    0.05 | 0.0062 |     544 B |        2.43 |
| Mask_Email               | ShortRun   | 3              | 1           |    73.23 ns |  12.965 ns |  0.711 ns |   1.00 |    0.00 | 0.0026 |     224 B |        1.00 |
| MaskObject_MultiField    | ShortRun   | 3              | 1           | 7,967.25 ns | 312.277 ns | 17.117 ns | 108.81 |    0.94 | 0.0610 |    6248 B |       27.89 |
| MaskObject_SingleField   | ShortRun   | 3              | 1           | 3,011.50 ns | 206.998 ns | 11.346 ns |  41.13 |    0.37 | 0.0267 |    2400 B |       10.71 |
| Mask_Phone               | ShortRun   | 3              | 1           |   321.98 ns |  52.648 ns |  2.886 ns |   4.40 |    0.05 | 0.0062 |     520 B |        2.32 |
