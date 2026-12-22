```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.20GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.95 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-IAMMPO : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

InvocationCount=1  UnrollFactor=1  

```
| Method                              | Job        | IterationCount | LaunchCount | WarmupCount | Mean       | Error         | StdDev      | Median     | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------------ |----------- |--------------- |------------ |------------ |-----------:|--------------:|------------:|-----------:|------:|--------:|----------:|------------:|
| RecordFailure                       | Job-IAMMPO | 15             | Default     | 5           |   297.8 ns |      43.37 ns |    36.22 ns |   286.0 ns |  0.14 |    0.04 |         - |        0.00 |
| GetState                            | Job-IAMMPO | 15             | Default     | 5           |   222.5 ns |      30.00 ns |    25.05 ns |   216.0 ns |  0.10 |    0.03 |         - |        0.00 |
| AcquireAndRecordSuccess_Combined    | Job-IAMMPO | 15             | Default     | 5           | 6,444.0 ns |   5,463.91 ns | 5,110.95 ns | 2,586.0 ns |  3.02 |    2.49 |     336 B |        0.76 |
| AcquireAndRecordFailure_Combined    | Job-IAMMPO | 15             | Default     | 5           | 2,078.3 ns |     112.51 ns |    87.84 ns | 2,089.5 ns |  0.97 |    0.23 |     336 B |        0.76 |
| AcquireAsync_WithAdaptiveThrottling | Job-IAMMPO | 15             | Default     | 5           | 2,172.2 ns |     140.05 ns |   116.95 ns | 2,158.0 ns |  1.02 |    0.25 |     440 B |        1.00 |
| RecordSuccess                       | Job-IAMMPO | 15             | Default     | 5           |   348.8 ns |      50.76 ns |    42.39 ns |   331.0 ns |  0.16 |    0.04 |         - |        0.00 |
| AcquireAsync_SimpleRateLimiting     | Job-IAMMPO | 15             | Default     | 5           | 2,469.3 ns |   1,999.06 ns | 1,560.74 ns | 2,030.0 ns |  1.00 |    0.00 |     440 B |        1.00 |
|                                     |            |                |             |             |            |               |             |            |       |         |           |             |
| RecordFailure                       | ShortRun   | 3              | 1           | 3           |   566.3 ns |   5,342.03 ns |   292.81 ns |   582.0 ns |  0.14 |    0.11 |         - |        0.00 |
| GetState                            | ShortRun   | 3              | 1           | 3           |   426.7 ns |   5,124.97 ns |   280.92 ns |   269.0 ns |  0.10 |    0.10 |         - |        0.00 |
| AcquireAndRecordSuccess_Combined    | ShortRun   | 3              | 1           | 3           | 7,485.7 ns |  90,859.55 ns | 4,980.32 ns | 5,632.0 ns |  1.83 |    1.68 |     336 B |        0.76 |
| AcquireAndRecordFailure_Combined    | ShortRun   | 3              | 1           | 3           | 9,554.0 ns | 137,677.08 ns | 7,546.55 ns | 8,896.0 ns |  2.33 |    2.36 |     336 B |        0.76 |
| AcquireAsync_WithAdaptiveThrottling | ShortRun   | 3              | 1           | 3           | 6,481.0 ns |  70,538.45 ns | 3,866.45 ns | 6,123.0 ns |  1.58 |    1.37 |     440 B |        1.00 |
| RecordSuccess                       | ShortRun   | 3              | 1           | 3           |   529.7 ns |   4,954.95 ns |   271.60 ns |   439.0 ns |  0.13 |    0.11 |         - |        0.00 |
| AcquireAsync_SimpleRateLimiting     | ShortRun   | 3              | 1           | 3           | 6,054.7 ns |  80,700.55 ns | 4,423.47 ns | 4,959.0 ns |  1.00 |    0.00 |     440 B |        1.00 |
