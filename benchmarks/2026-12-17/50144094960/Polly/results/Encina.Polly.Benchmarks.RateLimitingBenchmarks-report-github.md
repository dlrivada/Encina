```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.42 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-IAMMPO : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

InvocationCount=1  UnrollFactor=1  

```
| Method                              | Job        | IterationCount | LaunchCount | WarmupCount | Mean       | Error       | StdDev     | Median     | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------------ |----------- |--------------- |------------ |------------ |-----------:|------------:|-----------:|-----------:|------:|--------:|----------:|------------:|
| RecordFailure                       | Job-IAMMPO | 15             | Default     | 5           |   551.0 ns |    276.1 ns |   258.3 ns |   574.0 ns |  0.18 |    0.13 |         - |        0.00 |
| GetState                            | Job-IAMMPO | 15             | Default     | 5           |   467.1 ns |    273.3 ns |   255.6 ns |   441.0 ns |  0.15 |    0.12 |         - |        0.00 |
| AcquireAndRecordSuccess_Combined    | Job-IAMMPO | 15             | Default     | 5           | 2,528.4 ns |  2,168.9 ns | 2,028.8 ns | 1,658.0 ns |  0.80 |    0.83 |     336 B |        0.76 |
| AcquireAndRecordFailure_Combined    | Job-IAMMPO | 15             | Default     | 5           | 1,102.9 ns |    350.8 ns |   292.9 ns | 1,004.0 ns |  0.35 |    0.21 |     336 B |        0.76 |
| AcquireAsync_WithAdaptiveThrottling | Job-IAMMPO | 15             | Default     | 5           | 1,016.8 ns |    281.1 ns |   234.7 ns |   920.0 ns |  0.32 |    0.19 |     440 B |        1.00 |
| RecordSuccess                       | Job-IAMMPO | 15             | Default     | 5           |   611.9 ns |    161.0 ns |   142.7 ns |   605.0 ns |  0.19 |    0.12 |         - |        0.00 |
| AcquireAsync_SimpleRateLimiting     | Job-IAMMPO | 15             | Default     | 5           | 3,937.7 ns |  1,847.0 ns | 1,727.7 ns | 3,709.0 ns |  1.00 |    0.00 |     440 B |        1.00 |
|                                     |            |                |             |             |            |             |            |            |       |         |           |             |
| RecordFailure                       | ShortRun   | 3              | 1           | 3           |   532.3 ns |  6,627.8 ns |   363.3 ns |   560.0 ns |  0.13 |    0.11 |         - |        0.00 |
| GetState                            | ShortRun   | 3              | 1           | 3           | 1,053.0 ns | 13,430.8 ns |   736.2 ns | 1,163.0 ns |  0.25 |    0.22 |         - |        0.00 |
| AcquireAndRecordSuccess_Combined    | ShortRun   | 3              | 1           | 3           | 6,413.3 ns | 88,681.7 ns | 4,860.9 ns | 4,288.0 ns |  1.54 |    1.40 |     336 B |        0.76 |
| AcquireAndRecordFailure_Combined    | ShortRun   | 3              | 1           | 3           | 6,347.3 ns | 89,077.9 ns | 4,882.7 ns | 5,189.0 ns |  1.53 |    1.40 |     336 B |        0.76 |
| AcquireAsync_WithAdaptiveThrottling | ShortRun   | 3              | 1           | 3           | 4,238.7 ns | 33,559.4 ns | 1,839.5 ns | 3,252.0 ns |  1.02 |    0.69 |     440 B |        1.00 |
| RecordSuccess                       | ShortRun   | 3              | 1           | 3           |   357.3 ns |  6,106.0 ns |   334.7 ns |   230.0 ns |  0.09 |    0.09 |         - |        0.00 |
| AcquireAsync_SimpleRateLimiting     | ShortRun   | 3              | 1           | 3           | 6,031.7 ns | 87,496.9 ns | 4,796.0 ns | 3,975.0 ns |  1.00 |    0.00 |     440 B |        1.00 |
