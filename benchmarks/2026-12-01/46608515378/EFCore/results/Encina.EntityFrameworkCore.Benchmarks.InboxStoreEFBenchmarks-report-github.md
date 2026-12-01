```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.20GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.52 GB Available
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                  | Mean       | Error      | StdDev   | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------ |-----------:|-----------:|---------:|------:|--------:|-----------:|------------:|
| MarkAsProcessedAsync    |   312.4 μs |   580.0 μs | 31.79 μs |  1.16 |    0.10 |   34.19 KB |        1.07 |
| GetExpiredMessagesAsync | 3,743.5 μs | 1,681.9 μs | 92.19 μs | 13.90 |    0.41 | 2197.47 KB |       68.79 |
| AddAsync                |   182.6 μs |   330.5 μs | 18.11 μs |  0.68 |    0.06 |   23.56 KB |        0.74 |
| GetMessageAsync         |   269.5 μs |   113.5 μs |  6.22 μs |  1.00 |    0.00 |   31.95 KB |        1.00 |
