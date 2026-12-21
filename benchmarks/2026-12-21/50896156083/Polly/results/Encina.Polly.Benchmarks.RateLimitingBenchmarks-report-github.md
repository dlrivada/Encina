```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.68 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-IAMMPO : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

InvocationCount=1  UnrollFactor=1  

```
| Method                              | Job        | IterationCount | LaunchCount | WarmupCount | Mean       | Error        | StdDev      | Median     | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------------ |----------- |--------------- |------------ |------------ |-----------:|-------------:|------------:|-----------:|------:|--------:|----------:|------------:|
| RecordFailure                       | Job-IAMMPO | 15             | Default     | 5           |   142.9 ns |     59.47 ns |    52.72 ns |   131.5 ns |  0.05 |    0.03 |         - |        0.00 |
| GetState                            | Job-IAMMPO | 15             | Default     | 5           |   157.7 ns |     43.24 ns |    36.10 ns |   143.0 ns |  0.06 |    0.02 |         - |        0.00 |
| AcquireAndRecordSuccess_Combined    | Job-IAMMPO | 15             | Default     | 5           | 3,061.6 ns |    826.14 ns |   689.87 ns | 3,281.0 ns |  1.10 |    0.44 |     336 B |        0.76 |
| AcquireAndRecordFailure_Combined    | Job-IAMMPO | 15             | Default     | 5           | 1,442.5 ns |    508.83 ns |   424.90 ns | 1,204.0 ns |  0.52 |    0.23 |     336 B |        0.76 |
| AcquireAsync_WithAdaptiveThrottling | Job-IAMMPO | 15             | Default     | 5           | 1,085.0 ns |    297.16 ns |   248.14 ns |   987.0 ns |  0.39 |    0.16 |     440 B |        1.00 |
| RecordSuccess                       | Job-IAMMPO | 15             | Default     | 5           |   830.4 ns |    351.95 ns |   329.21 ns |   835.0 ns |  0.30 |    0.16 |         - |        0.00 |
| AcquireAsync_SimpleRateLimiting     | Job-IAMMPO | 15             | Default     | 5           | 3,014.5 ns |    878.53 ns |   778.80 ns | 3,141.0 ns |  1.00 |    0.00 |     440 B |        1.00 |
|                                     |            |                |             |             |            |              |             |            |       |         |           |             |
| RecordFailure                       | ShortRun   | 3              | 1           | 3           |   423.0 ns |  5,942.89 ns |   325.75 ns |   244.0 ns |  0.13 |    0.13 |         - |        0.00 |
| GetState                            | ShortRun   | 3              | 1           | 3           | 1,093.7 ns | 11,871.45 ns |   650.71 ns |   767.0 ns |  0.35 |    0.29 |         - |        0.00 |
| AcquireAndRecordSuccess_Combined    | ShortRun   | 3              | 1           | 3           | 5,043.3 ns | 49,258.57 ns | 2,700.03 ns | 6,048.0 ns |  1.59 |    1.29 |     336 B |        0.76 |
| AcquireAndRecordFailure_Combined    | ShortRun   | 3              | 1           | 3           | 4,345.0 ns | 37,987.27 ns | 2,082.21 ns | 4,605.0 ns |  1.37 |    1.06 |     336 B |        0.76 |
| AcquireAsync_WithAdaptiveThrottling | ShortRun   | 3              | 1           | 3           | 4,691.0 ns | 51,041.27 ns | 2,797.74 ns | 4,258.0 ns |  1.48 |    1.26 |     440 B |        1.00 |
| RecordSuccess                       | ShortRun   | 3              | 1           | 3           |   517.7 ns |  1,988.68 ns |   109.01 ns |   486.0 ns |  0.16 |    0.11 |         - |        0.00 |
| AcquireAsync_SimpleRateLimiting     | ShortRun   | 3              | 1           | 3           | 4,227.7 ns | 42,650.96 ns | 2,337.84 ns | 4,521.0 ns |  1.00 |    0.00 |     440 B |        1.00 |
