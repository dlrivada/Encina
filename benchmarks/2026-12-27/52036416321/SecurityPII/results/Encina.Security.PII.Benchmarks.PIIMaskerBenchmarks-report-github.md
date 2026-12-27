```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.23GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.16 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4


```
| Method                   | Job        | IterationCount | LaunchCount | WarmupCount | Mean        | Error     | StdDev    | Median      | Ratio  | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------- |----------- |--------------- |------------ |------------ |------------:|----------:|----------:|------------:|-------:|--------:|-------:|----------:|------------:|
| Mask_SSN                 | Job-YFEFPZ | 10             | Default     | 3           |   320.72 ns |  1.985 ns |  1.313 ns |   320.97 ns |   4.30 |    0.03 | 0.0062 |     520 B |        2.32 |
| Mask_WithRegexPattern    | Job-YFEFPZ | 10             | Default     | 3           |   430.77 ns |  1.718 ns |  1.137 ns |   430.61 ns |   5.78 |    0.04 | 0.0043 |     384 B |        1.71 |
| MaskObject_NoAttributes  | Job-YFEFPZ | 10             | Default     | 3           | 1,686.01 ns |  2.552 ns |  1.335 ns | 1,686.74 ns |  22.61 |    0.16 | 0.0114 |    1008 B |        4.50 |
| MaskForAudit_SingleField | Job-YFEFPZ | 10             | Default     | 3           | 2,998.25 ns |  8.601 ns |  5.689 ns | 2,996.85 ns |  40.20 |    0.28 | 0.0267 |    2400 B |       10.71 |
| MaskForAudit_NonGeneric  | Job-YFEFPZ | 10             | Default     | 3           | 2,919.71 ns |  9.490 ns |  6.277 ns | 2,918.04 ns |  39.15 |    0.28 | 0.0267 |    2240 B |       10.00 |
| MaskForLog_SingleField   | Job-YFEFPZ | 10             | Default     | 3           | 3,006.32 ns | 13.460 ns |  8.903 ns | 3,002.94 ns |  40.31 |    0.30 | 0.0229 |    2144 B |        9.57 |
| MaskForLog_MultiField    | Job-YFEFPZ | 10             | Default     | 3           | 5,820.72 ns |  7.122 ns |  4.711 ns | 5,821.03 ns |  78.05 |    0.54 | 0.0458 |    4248 B |       18.96 |
| Mask_CreditCard          | Job-YFEFPZ | 10             | Default     | 3           |   390.42 ns |  1.185 ns |  0.784 ns |   390.41 ns |   5.24 |    0.04 | 0.0062 |     544 B |        2.43 |
| Mask_Email               | Job-YFEFPZ | 10             | Default     | 3           |    74.58 ns |  0.903 ns |  0.537 ns |    74.64 ns |   1.00 |    0.00 | 0.0026 |     224 B |        1.00 |
| MaskObject_MultiField    | Job-YFEFPZ | 10             | Default     | 3           | 7,880.16 ns | 25.937 ns | 17.156 ns | 7,874.25 ns | 105.66 |    0.75 | 0.0610 |    6248 B |       27.89 |
| MaskObject_SingleField   | Job-YFEFPZ | 10             | Default     | 3           | 3,048.95 ns |  8.026 ns |  5.309 ns | 3,047.83 ns |  40.88 |    0.29 | 0.0267 |    2400 B |       10.71 |
| Mask_Phone               | Job-YFEFPZ | 10             | Default     | 3           |   327.89 ns |  4.465 ns |  2.953 ns |   329.19 ns |   4.40 |    0.05 | 0.0062 |     520 B |        2.32 |
|                          |            |                |             |             |             |           |           |             |        |         |        |           |             |
| Mask_SSN                 | MediumRun  | 15             | 2           | 10          |   320.43 ns |  0.939 ns |  1.377 ns |   320.78 ns |   4.12 |    0.11 | 0.0062 |     520 B |        2.32 |
| Mask_WithRegexPattern    | MediumRun  | 15             | 2           | 10          |   428.82 ns |  0.440 ns |  0.658 ns |   428.62 ns |   5.51 |    0.14 | 0.0043 |     384 B |        1.71 |
| MaskObject_NoAttributes  | MediumRun  | 15             | 2           | 10          | 1,680.40 ns |  7.504 ns | 11.000 ns | 1,684.76 ns |  21.61 |    0.57 | 0.0114 |    1008 B |        4.50 |
| MaskForAudit_SingleField | MediumRun  | 15             | 2           | 10          | 3,002.02 ns |  6.617 ns |  9.699 ns | 3,003.63 ns |  38.60 |    0.99 | 0.0267 |    2400 B |       10.71 |
| MaskForAudit_NonGeneric  | MediumRun  | 15             | 2           | 10          | 2,949.32 ns |  3.675 ns |  5.271 ns | 2,950.51 ns |  37.93 |    0.97 | 0.0267 |    2240 B |       10.00 |
| MaskForLog_SingleField   | MediumRun  | 15             | 2           | 10          | 3,012.38 ns | 10.555 ns | 15.472 ns | 3,016.80 ns |  38.74 |    1.01 | 0.0229 |    2144 B |        9.57 |
| MaskForLog_MultiField    | MediumRun  | 15             | 2           | 10          | 5,830.50 ns |  9.744 ns | 14.283 ns | 5,827.09 ns |  74.98 |    1.92 | 0.0458 |    4248 B |       18.96 |
| Mask_CreditCard          | MediumRun  | 15             | 2           | 10          |   386.00 ns |  1.370 ns |  1.964 ns |   385.76 ns |   4.96 |    0.13 | 0.0062 |     544 B |        2.43 |
| Mask_Email               | MediumRun  | 15             | 2           | 10          |    77.81 ns |  1.333 ns |  1.996 ns |    78.32 ns |   1.00 |    0.00 | 0.0026 |     224 B |        1.00 |
| MaskObject_MultiField    | MediumRun  | 15             | 2           | 10          | 7,945.02 ns | 43.702 ns | 61.264 ns | 7,978.14 ns | 102.17 |    2.72 | 0.0610 |    6248 B |       27.89 |
| MaskObject_SingleField   | MediumRun  | 15             | 2           | 10          | 3,051.32 ns | 12.273 ns | 18.370 ns | 3,048.92 ns |  39.24 |    1.03 | 0.0267 |    2400 B |       10.71 |
| Mask_Phone               | MediumRun  | 15             | 2           | 10          |   329.44 ns |  3.580 ns |  5.358 ns |   330.52 ns |   4.24 |    0.13 | 0.0062 |     520 B |        2.32 |
