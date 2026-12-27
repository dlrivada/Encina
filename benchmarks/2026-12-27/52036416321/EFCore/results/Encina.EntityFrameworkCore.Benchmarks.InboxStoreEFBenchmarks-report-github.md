```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.13GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.25 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  InvocationCount=1  IterationCount=15  
LaunchCount=2  UnrollFactor=1  WarmupCount=10  

```
| Method                  | Mean       | Error    | StdDev   | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------ |-----------:|---------:|---------:|------:|--------:|-----------:|------------:|
| MarkAsProcessedAsync    |   201.3 μs | 20.51 μs | 30.69 μs |  1.23 |    0.20 |   33.91 KB |        1.07 |
| GetExpiredMessagesAsync | 2,386.1 μs | 33.80 μs | 48.47 μs | 14.62 |    0.83 | 2184.19 KB |       68.93 |
| AddAsync                |   100.4 μs |  7.05 μs | 10.33 μs |  0.62 |    0.07 |   23.42 KB |        0.74 |
| GetMessageAsync         |   163.7 μs |  6.53 μs |  9.37 μs |  1.00 |    0.00 |   31.69 KB |        1.00 |
