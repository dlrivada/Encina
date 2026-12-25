```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.28 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  InvocationCount=1  IterationCount=15  
LaunchCount=2  UnrollFactor=1  WarmupCount=10  

```
| Method                  | Mean       | Error    | StdDev   | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------ |-----------:|---------:|---------:|------:|--------:|-----------:|------------:|
| MarkAsProcessedAsync    |   207.6 μs |  7.12 μs | 10.22 μs |  1.12 |    0.08 |   33.91 KB |        1.07 |
| GetExpiredMessagesAsync | 4,120.8 μs | 38.33 μs | 54.97 μs | 22.22 |    1.13 | 2184.04 KB |       68.92 |
| AddAsync                |   114.6 μs |  2.35 μs |  3.22 μs |  0.62 |    0.03 |   23.42 KB |        0.74 |
| GetMessageAsync         |   185.9 μs |  6.79 μs |  9.95 μs |  1.00 |    0.00 |   31.69 KB |        1.00 |
