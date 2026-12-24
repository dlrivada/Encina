```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.58GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.01 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                  | Mean       | Error      | StdDev    | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------ |-----------:|-----------:|----------:|------:|--------:|-----------:|------------:|
| MarkAsProcessedAsync    |   525.1 μs |   822.5 μs |  45.08 μs |  1.23 |    0.24 |   33.91 KB |        1.07 |
| GetExpiredMessagesAsync | 5,008.1 μs | 4,684.4 μs | 256.77 μs | 11.70 |    2.14 | 2184.19 KB |       68.93 |
| AddAsync                |   262.5 μs | 1,492.1 μs |  81.78 μs |  0.61 |    0.20 |   23.42 KB |        0.74 |
| GetMessageAsync         |   440.0 μs | 1,598.0 μs |  87.59 μs |  1.00 |    0.00 |   31.69 KB |        1.00 |
