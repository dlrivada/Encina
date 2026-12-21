```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.62 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                  | Mean       | Error      | StdDev   | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------ |-----------:|-----------:|---------:|------:|--------:|-----------:|------------:|
| MarkAsProcessedAsync    |   211.9 μs |   168.7 μs |  9.25 μs |  1.02 |    0.08 |   33.91 KB |        1.07 |
| GetExpiredMessagesAsync | 4,144.4 μs | 1,437.0 μs | 78.77 μs | 19.94 |    1.44 | 2184.04 KB |       68.92 |
| AddAsync                |   122.2 μs |   168.0 μs |  9.21 μs |  0.59 |    0.06 |   23.42 KB |        0.74 |
| GetMessageAsync         |   208.7 μs |   298.1 μs | 16.34 μs |  1.00 |    0.00 |   31.69 KB |        1.00 |
