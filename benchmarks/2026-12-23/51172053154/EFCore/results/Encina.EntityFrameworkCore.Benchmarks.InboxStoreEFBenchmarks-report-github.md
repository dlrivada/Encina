```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.66GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.65 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                  | Mean       | Error    | StdDev   | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------ |-----------:|---------:|---------:|------:|--------:|-----------:|------------:|
| MarkAsProcessedAsync    |   241.5 μs | 340.2 μs | 18.65 μs |  1.14 |    0.10 |   33.91 KB |        1.07 |
| GetExpiredMessagesAsync | 4,202.3 μs | 521.6 μs | 28.59 μs | 19.89 |    1.16 | 2184.19 KB |       68.93 |
| AddAsync                |   136.2 μs | 369.9 μs | 20.28 μs |  0.64 |    0.09 |   23.42 KB |        0.74 |
| GetMessageAsync         |   211.9 μs | 251.4 μs | 13.78 μs |  1.00 |    0.00 |   31.69 KB |        1.00 |
