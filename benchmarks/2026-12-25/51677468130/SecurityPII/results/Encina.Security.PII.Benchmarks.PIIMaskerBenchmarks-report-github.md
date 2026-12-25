```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.53 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  MediumRun  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3


```
| Method                   | Job        | IterationCount | LaunchCount | WarmupCount | Mean         | Error      | StdDev     | Median       | Ratio  | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------- |----------- |--------------- |------------ |------------ |-------------:|-----------:|-----------:|-------------:|-------:|--------:|-------:|----------:|------------:|
| Mask_SSN                 | Job-YFEFPZ | 10             | Default     | 3           |    436.97 ns |   5.855 ns |   3.873 ns |    438.21 ns |   4.34 |    0.07 | 0.0310 |     520 B |        2.32 |
| Mask_WithRegexPattern    | Job-YFEFPZ | 10             | Default     | 3           |    618.88 ns |   4.681 ns |   2.786 ns |    617.56 ns |   6.15 |    0.10 | 0.0229 |     384 B |        1.71 |
| MaskObject_NoAttributes  | Job-YFEFPZ | 10             | Default     | 3           |  2,663.44 ns |  11.799 ns |   7.805 ns |  2,660.47 ns |  26.45 |    0.40 | 0.0572 |    1008 B |        4.50 |
| MaskForAudit_SingleField | Job-YFEFPZ | 10             | Default     | 3           |  5,144.66 ns |  16.014 ns |   8.376 ns |  5,144.38 ns |  51.09 |    0.77 | 0.1373 |    2400 B |       10.71 |
| MaskForAudit_NonGeneric  | Job-YFEFPZ | 10             | Default     | 3           |  4,919.63 ns | 124.257 ns |  82.188 ns |  4,882.78 ns |  48.86 |    1.07 | 0.1297 |    2240 B |       10.00 |
| MaskForLog_SingleField   | Job-YFEFPZ | 10             | Default     | 3           |  5,034.55 ns |  25.347 ns |  13.257 ns |  5,035.96 ns |  50.00 |    0.76 | 0.1221 |    2144 B |        9.57 |
| MaskForLog_MultiField    | Job-YFEFPZ | 10             | Default     | 3           |  9,301.92 ns |  51.870 ns |  34.308 ns |  9,295.09 ns |  92.38 |    1.43 | 0.2441 |    4248 B |       18.96 |
| Mask_CreditCard          | Job-YFEFPZ | 10             | Default     | 3           |    529.40 ns |   3.426 ns |   2.266 ns |    528.98 ns |   5.26 |    0.08 | 0.0324 |     544 B |        2.43 |
| Mask_Email               | Job-YFEFPZ | 10             | Default     | 3           |    100.71 ns |   2.392 ns |   1.582 ns |    100.92 ns |   1.00 |    0.00 | 0.0134 |     224 B |        1.00 |
| MaskObject_MultiField    | Job-YFEFPZ | 10             | Default     | 3           | 12,397.34 ns | 166.923 ns |  99.333 ns | 12,387.01 ns | 123.13 |    2.07 | 0.3662 |    6248 B |       27.89 |
| MaskObject_SingleField   | Job-YFEFPZ | 10             | Default     | 3           |  5,304.66 ns |  33.255 ns |  19.789 ns |  5,293.76 ns |  52.68 |    0.81 | 0.1373 |    2400 B |       10.71 |
| Mask_Phone               | Job-YFEFPZ | 10             | Default     | 3           |    434.78 ns |   4.213 ns |   2.787 ns |    434.94 ns |   4.32 |    0.07 | 0.0310 |     520 B |        2.32 |
|                          |            |                |             |             |              |            |            |              |        |         |        |           |             |
| Mask_SSN                 | MediumRun  | 15             | 2           | 10          |    419.02 ns |   1.933 ns |   2.833 ns |    419.43 ns |   4.21 |    0.05 | 0.0310 |     520 B |        2.32 |
| Mask_WithRegexPattern    | MediumRun  | 15             | 2           | 10          |    608.21 ns |   7.575 ns |  11.104 ns |    614.89 ns |   6.12 |    0.13 | 0.0229 |     384 B |        1.71 |
| MaskObject_NoAttributes  | MediumRun  | 15             | 2           | 10          |  2,692.56 ns |   8.176 ns |  11.461 ns |  2,690.28 ns |  27.08 |    0.30 | 0.0572 |    1008 B |        4.50 |
| MaskForAudit_SingleField | MediumRun  | 15             | 2           | 10          |  5,196.07 ns |  35.304 ns |  50.632 ns |  5,199.67 ns |  52.25 |    0.73 | 0.1373 |    2400 B |       10.71 |
| MaskForAudit_NonGeneric  | MediumRun  | 15             | 2           | 10          |  4,974.64 ns |  42.460 ns |  59.523 ns |  4,984.19 ns |  50.02 |    0.78 | 0.1297 |    2240 B |       10.00 |
| MaskForLog_SingleField   | MediumRun  | 15             | 2           | 10          |  5,063.10 ns |   9.515 ns |  13.646 ns |  5,064.50 ns |  50.91 |    0.54 | 0.1221 |    2144 B |        9.57 |
| MaskForLog_MultiField    | MediumRun  | 15             | 2           | 10          |  9,251.28 ns |  71.270 ns | 104.466 ns |  9,223.15 ns |  93.03 |    1.41 | 0.2441 |    4248 B |       18.96 |
| Mask_CreditCard          | MediumRun  | 15             | 2           | 10          |    529.36 ns |   3.127 ns |   4.681 ns |    528.23 ns |   5.32 |    0.07 | 0.0324 |     544 B |        2.43 |
| Mask_Email               | MediumRun  | 15             | 2           | 10          |     99.46 ns |   0.743 ns |   1.042 ns |     99.45 ns |   1.00 |    0.00 | 0.0134 |     224 B |        1.00 |
| MaskObject_MultiField    | MediumRun  | 15             | 2           | 10          | 12,266.78 ns |  36.427 ns |  53.394 ns | 12,279.51 ns | 123.35 |    1.38 | 0.3662 |    6248 B |       27.89 |
| MaskObject_SingleField   | MediumRun  | 15             | 2           | 10          |  5,190.08 ns |  35.198 ns |  52.683 ns |  5,192.68 ns |  52.19 |    0.75 | 0.1373 |    2400 B |       10.71 |
| Mask_Phone               | MediumRun  | 15             | 2           | 10          |    451.34 ns |   3.036 ns |   4.544 ns |    450.47 ns |   4.54 |    0.06 | 0.0310 |     520 B |        2.32 |
