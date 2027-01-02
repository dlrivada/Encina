```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.66GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.26 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                   | Job        | IterationCount | LaunchCount | Mean         | Error      | StdDev    | Ratio  | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------- |----------- |--------------- |------------ |-------------:|-----------:|----------:|-------:|--------:|-------:|----------:|------------:|
| Mask_SSN                 | Job-YFEFPZ | 10             | Default     |    326.77 ns |   3.024 ns |  2.000 ns |   4.65 |    0.03 | 0.0310 |     520 B |        2.32 |
| Mask_WithRegexPattern    | Job-YFEFPZ | 10             | Default     |    454.95 ns |   1.468 ns |  0.874 ns |   6.47 |    0.03 | 0.0229 |     384 B |        1.71 |
| MaskObject_NoAttributes  | Job-YFEFPZ | 10             | Default     |  2,391.32 ns |   7.678 ns |  4.569 ns |  34.01 |    0.16 | 0.0763 |    1328 B |        5.93 |
| MaskForAudit_SingleField | Job-YFEFPZ | 10             | Default     |  4,176.48 ns |  26.029 ns | 13.614 ns |  59.40 |    0.31 | 0.1526 |    2600 B |       11.61 |
| MaskForAudit_NonGeneric  | Job-YFEFPZ | 10             | Default     |  4,068.10 ns |  23.554 ns | 15.579 ns |  57.86 |    0.33 | 0.1450 |    2440 B |       10.89 |
| MaskForLog_SingleField   | Job-YFEFPZ | 10             | Default     |  4,256.71 ns |  44.413 ns | 29.377 ns |  60.54 |    0.48 | 0.1373 |    2312 B |       10.32 |
| MaskForLog_MultiField    | Job-YFEFPZ | 10             | Default     |  7,612.64 ns |  36.944 ns | 24.436 ns | 108.28 |    0.57 | 0.2594 |    4368 B |       19.50 |
| Mask_CreditCard          | Job-YFEFPZ | 10             | Default     |    405.94 ns |   5.488 ns |  3.630 ns |   5.77 |    0.06 | 0.0324 |     544 B |        2.43 |
| Mask_Email               | Job-YFEFPZ | 10             | Default     |     70.31 ns |   0.477 ns |  0.315 ns |   1.00 |    0.00 | 0.0134 |     224 B |        1.00 |
| MaskObject_MultiField    | Job-YFEFPZ | 10             | Default     | 10,381.21 ns |  85.246 ns | 56.385 ns | 147.65 |    0.99 | 0.3815 |    6400 B |       28.57 |
| MaskObject_SingleField   | Job-YFEFPZ | 10             | Default     |  4,177.18 ns |  31.277 ns | 20.688 ns |  59.41 |    0.38 | 0.1526 |    2600 B |       11.61 |
| Mask_Phone               | Job-YFEFPZ | 10             | Default     |    338.75 ns |   5.812 ns |  3.844 ns |   4.82 |    0.06 | 0.0310 |     520 B |        2.32 |
|                          |            |                |             |              |            |           |        |         |        |           |             |
| Mask_SSN                 | ShortRun   | 3              | 1           |    331.28 ns |  55.961 ns |  3.067 ns |   4.70 |    0.06 | 0.0310 |     520 B |        2.32 |
| Mask_WithRegexPattern    | ShortRun   | 3              | 1           |    437.07 ns |  62.404 ns |  3.421 ns |   6.21 |    0.07 | 0.0229 |     384 B |        1.71 |
| MaskObject_NoAttributes  | ShortRun   | 3              | 1           |  2,392.12 ns | 282.067 ns | 15.461 ns |  33.97 |    0.37 | 0.0763 |    1328 B |        5.93 |
| MaskForAudit_SingleField | ShortRun   | 3              | 1           |  4,195.06 ns | 144.172 ns |  7.903 ns |  59.57 |    0.56 | 0.1526 |    2600 B |       11.61 |
| MaskForAudit_NonGeneric  | ShortRun   | 3              | 1           |  4,044.98 ns | 617.413 ns | 33.842 ns |  57.44 |    0.67 | 0.1450 |    2440 B |       10.89 |
| MaskForLog_SingleField   | ShortRun   | 3              | 1           |  4,336.42 ns | 540.912 ns | 29.649 ns |  61.58 |    0.67 | 0.1373 |    2312 B |       10.32 |
| MaskForLog_MultiField    | ShortRun   | 3              | 1           |  7,692.50 ns | 227.599 ns | 12.475 ns | 109.23 |    1.01 | 0.2594 |    4368 B |       19.50 |
| Mask_CreditCard          | ShortRun   | 3              | 1           |    407.70 ns |  25.560 ns |  1.401 ns |   5.79 |    0.06 | 0.0324 |     544 B |        2.43 |
| Mask_Email               | ShortRun   | 3              | 1           |     70.43 ns |  13.684 ns |  0.750 ns |   1.00 |    0.00 | 0.0134 |     224 B |        1.00 |
| MaskObject_MultiField    | ShortRun   | 3              | 1           | 10,327.65 ns | 589.075 ns | 32.289 ns | 146.65 |    1.40 | 0.3815 |    6400 B |       28.57 |
| MaskObject_SingleField   | ShortRun   | 3              | 1           |  4,230.85 ns | 252.999 ns | 13.868 ns |  60.08 |    0.58 | 0.1526 |    2600 B |       11.61 |
| Mask_Phone               | ShortRun   | 3              | 1           |    339.85 ns |  77.970 ns |  4.274 ns |   4.83 |    0.07 | 0.0310 |     520 B |        2.32 |
