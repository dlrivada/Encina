```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.96GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.68 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-IAMMPO : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

InvocationCount=1  UnrollFactor=1  

```
| Method                              | Job        | IterationCount | LaunchCount | WarmupCount | Mean       | Error         | StdDev      | Median     | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------------ |----------- |--------------- |------------ |------------ |-----------:|--------------:|------------:|-----------:|------:|--------:|----------:|------------:|
| RecordFailure                       | Job-IAMMPO | 15             | Default     | 5           |   518.9 ns |     283.01 ns |   264.73 ns |   527.0 ns |  0.22 |    0.12 |         - |        0.00 |
| GetState                            | Job-IAMMPO | 15             | Default     | 5           |   166.4 ns |      72.69 ns |    64.44 ns |   128.5 ns |  0.07 |    0.03 |         - |        0.00 |
| AcquireAndRecordSuccess_Combined    | Job-IAMMPO | 15             | Default     | 5           | 1,500.8 ns |     594.31 ns |   496.27 ns | 1,394.0 ns |  0.64 |    0.25 |     336 B |        0.76 |
| AcquireAndRecordFailure_Combined    | Job-IAMMPO | 15             | Default     | 5           | 3,217.5 ns |   2,609.39 ns | 2,178.96 ns | 2,588.0 ns |  1.37 |    0.96 |     336 B |        0.76 |
| AcquireAsync_WithAdaptiveThrottling | Job-IAMMPO | 15             | Default     | 5           | 1,089.8 ns |     261.09 ns |   218.02 ns |   989.0 ns |  0.46 |    0.14 |     440 B |        1.00 |
| RecordSuccess                       | Job-IAMMPO | 15             | Default     | 5           |   611.2 ns |     304.83 ns |   254.55 ns |   554.0 ns |  0.26 |    0.12 |         - |        0.00 |
| AcquireAsync_SimpleRateLimiting     | Job-IAMMPO | 15             | Default     | 5           | 2,448.2 ns |     545.48 ns |   455.50 ns | 2,443.0 ns |  1.00 |    0.00 |     440 B |        1.00 |
|                                     |            |                |             |             |            |               |             |            |       |         |           |             |
| RecordFailure                       | ShortRun   | 3              | 1           | 3           |   417.0 ns |   4,738.70 ns |   259.74 ns |   430.0 ns |  0.17 |    0.21 |         - |        0.00 |
| GetState                            | ShortRun   | 3              | 1           | 3           |   499.7 ns |     853.82 ns |    46.80 ns |   521.0 ns |  0.21 |    0.20 |         - |        0.00 |
| AcquireAndRecordSuccess_Combined    | ShortRun   | 3              | 1           | 3           | 7,334.7 ns | 119,009.41 ns | 6,523.31 ns | 4,886.0 ns |  3.07 |    4.34 |     336 B |        0.76 |
| AcquireAndRecordFailure_Combined    | ShortRun   | 3              | 1           | 3           | 4,245.0 ns |  36,725.89 ns | 2,013.07 ns | 5,050.0 ns |  1.78 |    1.97 |     336 B |        0.76 |
| AcquireAsync_WithAdaptiveThrottling | ShortRun   | 3              | 1           | 3           | 4,357.7 ns |  41,256.76 ns | 2,261.42 ns | 4,614.0 ns |  1.83 |    2.07 |     440 B |        1.00 |
| RecordSuccess                       | ShortRun   | 3              | 1           | 3           |   374.0 ns |   4,385.94 ns |   240.41 ns |   344.0 ns |  0.16 |    0.19 |         - |        0.00 |
| AcquireAsync_SimpleRateLimiting     | ShortRun   | 3              | 1           | 3           | 5,848.3 ns | 103,371.50 ns | 5,666.14 ns | 4,387.0 ns |  1.00 |    0.00 |     440 B |        1.00 |
