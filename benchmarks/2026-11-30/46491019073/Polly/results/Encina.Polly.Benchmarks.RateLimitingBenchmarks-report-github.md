```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.65GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.87 GB Available
.NET SDK 10.0.404
  [Host]     : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  Job-IAMMPO : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

InvocationCount=1  UnrollFactor=1  

```
| Method                              | Job        | IterationCount | LaunchCount | WarmupCount | Mean       | Error        | StdDev      | Median     | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------------ |----------- |--------------- |------------ |------------ |-----------:|-------------:|------------:|-----------:|------:|--------:|----------:|------------:|
| RecordFailure                       | Job-IAMMPO | 15             | Default     | 5           |   354.7 ns |     45.20 ns |    42.28 ns |   360.0 ns |  0.16 |    0.02 |         - |        0.00 |
| GetState                            | Job-IAMMPO | 15             | Default     | 5           |   385.1 ns |     27.48 ns |    25.71 ns |   390.0 ns |  0.17 |    0.02 |         - |        0.00 |
| AcquireAndRecordSuccess_Combined    | Job-IAMMPO | 15             | Default     | 5           | 2,933.8 ns |    227.97 ns |   202.09 ns | 2,874.0 ns |  1.32 |    0.15 |     336 B |        0.76 |
| AcquireAndRecordFailure_Combined    | Job-IAMMPO | 15             | Default     | 5           | 2,445.4 ns |    268.30 ns |   224.04 ns | 2,364.0 ns |  1.10 |    0.14 |     336 B |        0.76 |
| AcquireAsync_WithAdaptiveThrottling | Job-IAMMPO | 15             | Default     | 5           | 2,168.6 ns |    135.61 ns |   113.24 ns | 2,173.0 ns |  0.97 |    0.10 |     440 B |        1.00 |
| RecordSuccess                       | Job-IAMMPO | 15             | Default     | 5           |   221.2 ns |     40.70 ns |    31.78 ns |   220.0 ns |  0.10 |    0.02 |         - |        0.00 |
| AcquireAsync_SimpleRateLimiting     | Job-IAMMPO | 15             | Default     | 5           | 2,244.8 ns |    251.91 ns |   210.36 ns | 2,253.0 ns |  1.00 |    0.00 |     440 B |        1.00 |
|                                     |            |                |             |             |            |              |             |            |       |         |           |             |
| RecordFailure                       | ShortRun   | 3              | 1           | 3           |   434.0 ns |  2,082.26 ns |   114.14 ns |   401.0 ns |  0.14 |    0.07 |         - |        0.00 |
| GetState                            | ShortRun   | 3              | 1           | 3           |   467.3 ns |  2,171.72 ns |   119.04 ns |   531.0 ns |  0.15 |    0.08 |         - |        0.00 |
| AcquireAndRecordSuccess_Combined    | ShortRun   | 3              | 1           | 3           | 4,904.0 ns | 67,308.21 ns | 3,689.39 ns | 2,804.0 ns |  1.53 |    1.30 |     336 B |        0.76 |
| AcquireAndRecordFailure_Combined    | ShortRun   | 3              | 1           | 3           | 5,491.7 ns | 77,711.18 ns | 4,259.61 ns | 3,476.0 ns |  1.72 |    1.49 |     336 B |        0.76 |
| AcquireAsync_WithAdaptiveThrottling | ShortRun   | 3              | 1           | 3           | 5,150.7 ns | 77,427.45 ns | 4,244.06 ns | 3,234.0 ns |  1.61 |    1.46 |     440 B |        1.00 |
| RecordSuccess                       | ShortRun   | 3              | 1           | 3           |   477.7 ns |  1,485.87 ns |    81.45 ns |   441.0 ns |  0.15 |    0.07 |         - |        0.00 |
| AcquireAsync_SimpleRateLimiting     | ShortRun   | 3              | 1           | 3           | 4,440.3 ns | 63,084.62 ns | 3,457.88 ns | 2,474.0 ns |  1.00 |    0.00 |     440 B |        1.00 |
