```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.63GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.6 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                   | Job        | IterationCount | LaunchCount | Mean        | Error      | StdDev    | Ratio  | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------- |----------- |--------------- |------------ |------------:|-----------:|----------:|-------:|--------:|-------:|----------:|------------:|
| Mask_SSN                 | Job-YFEFPZ | 10             | Default     |   337.88 ns |   3.571 ns |  2.362 ns |   4.52 |    0.03 | 0.0310 |     520 B |        2.32 |
| Mask_WithRegexPattern    | Job-YFEFPZ | 10             | Default     |   464.39 ns |   4.755 ns |  2.829 ns |   6.21 |    0.04 | 0.0229 |     384 B |        1.71 |
| MaskObject_NoAttributes  | Job-YFEFPZ | 10             | Default     | 1,934.64 ns |   8.541 ns |  5.082 ns |  25.88 |    0.11 | 0.0572 |    1008 B |        4.50 |
| MaskForAudit_SingleField | Job-YFEFPZ | 10             | Default     | 3,558.14 ns |  23.019 ns | 12.040 ns |  47.60 |    0.23 | 0.1411 |    2400 B |       10.71 |
| MaskForAudit_NonGeneric  | Job-YFEFPZ | 10             | Default     | 3,511.65 ns |  19.880 ns | 13.150 ns |  46.98 |    0.24 | 0.1335 |    2240 B |       10.00 |
| MaskForLog_SingleField   | Job-YFEFPZ | 10             | Default     | 3,605.99 ns |  17.859 ns | 10.628 ns |  48.24 |    0.22 | 0.1259 |    2144 B |        9.57 |
| MaskForLog_MultiField    | Job-YFEFPZ | 10             | Default     | 6,369.49 ns |  39.853 ns | 23.716 ns |  85.21 |    0.43 | 0.2518 |    4248 B |       18.96 |
| Mask_CreditCard          | Job-YFEFPZ | 10             | Default     |   434.41 ns |   6.929 ns |  4.124 ns |   5.81 |    0.06 | 0.0324 |     544 B |        2.43 |
| Mask_Email               | Job-YFEFPZ | 10             | Default     |    74.75 ns |   0.546 ns |  0.286 ns |   1.00 |    0.00 | 0.0134 |     224 B |        1.00 |
| MaskObject_MultiField    | Job-YFEFPZ | 10             | Default     | 8,709.98 ns | 142.335 ns | 94.146 ns | 116.52 |    1.27 | 0.3662 |    6248 B |       27.89 |
| MaskObject_SingleField   | Job-YFEFPZ | 10             | Default     | 3,613.34 ns |  29.656 ns | 17.648 ns |  48.34 |    0.28 | 0.1411 |    2400 B |       10.71 |
| Mask_Phone               | Job-YFEFPZ | 10             | Default     |   347.40 ns |   3.200 ns |  2.117 ns |   4.65 |    0.03 | 0.0310 |     520 B |        2.32 |
|                          |            |                |             |             |            |           |        |         |        |           |             |
| Mask_SSN                 | ShortRun   | 3              | 1           |   347.00 ns | 104.121 ns |  5.707 ns |   4.69 |    0.07 | 0.0310 |     520 B |        2.32 |
| Mask_WithRegexPattern    | ShortRun   | 3              | 1           |   468.10 ns |  20.723 ns |  1.136 ns |   6.32 |    0.02 | 0.0229 |     384 B |        1.71 |
| MaskObject_NoAttributes  | ShortRun   | 3              | 1           | 1,975.24 ns | 402.709 ns | 22.074 ns |  26.68 |    0.27 | 0.0572 |    1008 B |        4.50 |
| MaskForAudit_SingleField | ShortRun   | 3              | 1           | 3,674.45 ns | 710.267 ns | 38.932 ns |  49.64 |    0.48 | 0.1411 |    2400 B |       10.71 |
| MaskForAudit_NonGeneric  | ShortRun   | 3              | 1           | 3,564.65 ns | 174.332 ns |  9.556 ns |  48.15 |    0.19 | 0.1335 |    2240 B |       10.00 |
| MaskForLog_SingleField   | ShortRun   | 3              | 1           | 3,598.26 ns | 105.547 ns |  5.785 ns |  48.61 |    0.16 | 0.1259 |    2144 B |        9.57 |
| MaskForLog_MultiField    | ShortRun   | 3              | 1           | 6,411.49 ns | 680.454 ns | 37.298 ns |  86.61 |    0.51 | 0.2518 |    4248 B |       18.96 |
| Mask_CreditCard          | ShortRun   | 3              | 1           |   426.63 ns | 199.837 ns | 10.954 ns |   5.76 |    0.13 | 0.0324 |     544 B |        2.43 |
| Mask_Email               | ShortRun   | 3              | 1           |    74.03 ns |   4.812 ns |  0.264 ns |   1.00 |    0.00 | 0.0134 |     224 B |        1.00 |
| MaskObject_MultiField    | ShortRun   | 3              | 1           | 8,633.80 ns | 533.155 ns | 29.224 ns | 116.63 |    0.50 | 0.3662 |    6248 B |       27.89 |
| MaskObject_SingleField   | ShortRun   | 3              | 1           | 3,642.81 ns | 171.566 ns |  9.404 ns |  49.21 |    0.19 | 0.1411 |    2400 B |       10.71 |
| Mask_Phone               | ShortRun   | 3              | 1           |   370.18 ns |  50.596 ns |  2.773 ns |   5.00 |    0.04 | 0.0310 |     520 B |        2.32 |
