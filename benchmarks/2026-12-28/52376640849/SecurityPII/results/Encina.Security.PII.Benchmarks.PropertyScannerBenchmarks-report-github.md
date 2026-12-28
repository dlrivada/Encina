```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.65GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.88 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                               | Job        | IterationCount | LaunchCount | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------------- |----------- |--------------- |------------ |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| MaskObject_SingleField_WarmCache     | Job-YFEFPZ | 10             | Default     | 3.677 μs | 0.0280 μs | 0.0167 μs |  1.00 |    0.00 | 0.1411 |    2400 B |        1.00 |
| MaskObject_MultiField_WarmCache      | Job-YFEFPZ | 10             | Default     | 8.560 μs | 0.0562 μs | 0.0372 μs |  2.33 |    0.01 | 0.3662 |    6248 B |        2.60 |
| MaskObject_NoAttributes_WarmCache    | Job-YFEFPZ | 10             | Default     | 1.959 μs | 0.0158 μs | 0.0105 μs |  0.53 |    0.00 | 0.0572 |    1008 B |        0.42 |
| MaskObject_MixedAttributes_WarmCache | Job-YFEFPZ | 10             | Default     | 5.406 μs | 0.0826 μs | 0.0546 μs |  1.47 |    0.02 | 0.2213 |    3784 B |        1.58 |
| MaskForAudit_SingleField             | Job-YFEFPZ | 10             | Default     | 3.693 μs | 0.0186 μs | 0.0111 μs |  1.00 |    0.01 | 0.1411 |    2400 B |        1.00 |
| MaskForAudit_NonGeneric              | Job-YFEFPZ | 10             | Default     | 8.228 μs | 0.0595 μs | 0.0354 μs |  2.24 |    0.01 | 0.3510 |    5944 B |        2.48 |
|                                      |            |                |             |          |           |           |       |         |        |           |             |
| MaskObject_SingleField_WarmCache     | ShortRun   | 3              | 1           | 3.633 μs | 0.2838 μs | 0.0156 μs |  1.00 |    0.00 | 0.1411 |    2400 B |        1.00 |
| MaskObject_MultiField_WarmCache      | ShortRun   | 3              | 1           | 8.660 μs | 0.4576 μs | 0.0251 μs |  2.38 |    0.01 | 0.3662 |    6248 B |        2.60 |
| MaskObject_NoAttributes_WarmCache    | ShortRun   | 3              | 1           | 1.968 μs | 0.1845 μs | 0.0101 μs |  0.54 |    0.00 | 0.0572 |    1008 B |        0.42 |
| MaskObject_MixedAttributes_WarmCache | ShortRun   | 3              | 1           | 5.468 μs | 0.9634 μs | 0.0528 μs |  1.51 |    0.01 | 0.2213 |    3784 B |        1.58 |
| MaskForAudit_SingleField             | ShortRun   | 3              | 1           | 3.677 μs | 0.1244 μs | 0.0068 μs |  1.01 |    0.00 | 0.1411 |    2400 B |        1.00 |
| MaskForAudit_NonGeneric              | ShortRun   | 3              | 1           | 8.381 μs | 1.0815 μs | 0.0593 μs |  2.31 |    0.02 | 0.3510 |    5944 B |        2.48 |
