```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.66GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.59 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                  | Mean       | Error     | StdDev   | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------ |-----------:|----------:|---------:|------:|--------:|-----------:|------------:|
| MarkAsProcessedAsync    |   224.8 μs | 323.31 μs | 17.72 μs |  1.14 |    0.08 |   33.91 KB |        1.07 |
| GetExpiredMessagesAsync | 4,160.0 μs | 687.81 μs | 37.70 μs | 21.06 |    0.42 | 2184.04 KB |       68.92 |
| AddAsync                |   126.3 μs |  75.34 μs |  4.13 μs |  0.64 |    0.02 |   23.42 KB |        0.74 |
| GetMessageAsync         |   197.5 μs |  75.29 μs |  4.13 μs |  1.00 |    0.00 |   31.69 KB |        1.00 |
