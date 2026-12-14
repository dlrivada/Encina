```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.00GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.08 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                  | Mean       | Error      | StdDev   | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------ |-----------:|-----------:|---------:|------:|--------:|-----------:|------------:|
| MarkAsProcessedAsync    |   331.5 μs |   464.0 μs | 25.43 μs |  1.02 |    0.08 |   33.91 KB |        1.07 |
| GetExpiredMessagesAsync | 4,254.4 μs | 1,394.3 μs | 76.43 μs | 13.07 |    0.68 | 2184.04 KB |       68.92 |
| AddAsync                |   196.2 μs |   382.8 μs | 20.98 μs |  0.60 |    0.06 |   23.42 KB |        0.74 |
| GetMessageAsync         |   326.1 μs |   333.1 μs | 18.26 μs |  1.00 |    0.00 |   31.69 KB |        1.00 |
