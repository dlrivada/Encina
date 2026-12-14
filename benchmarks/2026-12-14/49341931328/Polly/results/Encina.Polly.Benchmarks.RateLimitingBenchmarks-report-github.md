```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.22 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-IAMMPO : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

InvocationCount=1  UnrollFactor=1  

```
| Method                              | Job        | IterationCount | LaunchCount | WarmupCount | Mean        | Error         | StdDev       | Median      | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------------ |----------- |--------------- |------------ |------------ |------------:|--------------:|-------------:|------------:|------:|--------:|----------:|------------:|
| RecordFailure                       | Job-IAMMPO | 15             | Default     | 5           |    296.1 ns |     182.39 ns |    161.68 ns |    237.5 ns |  0.29 |    0.17 |         - |        0.00 |
| GetState                            | Job-IAMMPO | 15             | Default     | 5           |    128.5 ns |      79.80 ns |     66.64 ns |    105.0 ns |  0.13 |    0.07 |         - |        0.00 |
| AcquireAndRecordSuccess_Combined    | Job-IAMMPO | 15             | Default     | 5           |  1,120.5 ns |     333.15 ns |    278.20 ns |    962.0 ns |  1.11 |    0.38 |     336 B |        0.76 |
| AcquireAndRecordFailure_Combined    | Job-IAMMPO | 15             | Default     | 5           |  1,177.5 ns |     303.00 ns |    253.02 ns |  1,081.0 ns |  1.17 |    0.37 |     336 B |        0.76 |
| AcquireAsync_WithAdaptiveThrottling | Job-IAMMPO | 15             | Default     | 5           |  1,196.4 ns |     517.19 ns |    431.88 ns |    953.0 ns |  1.19 |    0.51 |     440 B |        1.00 |
| RecordSuccess                       | Job-IAMMPO | 15             | Default     | 5           |    554.6 ns |     200.70 ns |    187.73 ns |    491.0 ns |  0.55 |    0.23 |         - |        0.00 |
| AcquireAsync_SimpleRateLimiting     | Job-IAMMPO | 15             | Default     | 5           |  1,074.4 ns |     359.70 ns |    300.37 ns |    933.0 ns |  1.00 |    0.00 |     440 B |        1.00 |
|                                     |            |                |             |             |             |               |              |             |       |         |           |             |
| RecordFailure                       | ShortRun   | 3              | 1           | 3           |  1,685.0 ns |  17,819.92 ns |    976.77 ns |  1,160.0 ns |  0.21 |    0.17 |         - |        0.00 |
| GetState                            | ShortRun   | 3              | 1           | 3           |    951.0 ns |   7,235.36 ns |    396.59 ns |    998.0 ns |  0.12 |    0.08 |         - |        0.00 |
| AcquireAndRecordSuccess_Combined    | ShortRun   | 3              | 1           | 3           |  4,008.7 ns |  50,246.83 ns |  2,754.20 ns |  3,897.0 ns |  0.49 |    0.45 |     336 B |        0.76 |
| AcquireAndRecordFailure_Combined    | ShortRun   | 3              | 1           | 3           | 10,051.7 ns | 196,900.46 ns | 10,792.78 ns |  5,498.0 ns |  1.24 |    1.51 |     336 B |        0.76 |
| AcquireAsync_WithAdaptiveThrottling | ShortRun   | 3              | 1           | 3           |  4,448.0 ns |  44,181.12 ns |  2,421.72 ns |  4,380.0 ns |  0.55 |    0.44 |     440 B |        1.00 |
| RecordSuccess                       | ShortRun   | 3              | 1           | 3           |    339.3 ns |   1,507.22 ns |     82.62 ns |    384.0 ns |  0.04 |    0.03 |         - |        0.00 |
| AcquireAsync_SimpleRateLimiting     | ShortRun   | 3              | 1           | 3           | 10,792.0 ns | 111,620.23 ns |  6,118.28 ns | 11,005.0 ns |  1.00 |    0.00 |     440 B |        1.00 |
