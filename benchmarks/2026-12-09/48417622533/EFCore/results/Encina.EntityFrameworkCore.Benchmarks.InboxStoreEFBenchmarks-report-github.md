```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.18 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                  | Mean       | Error      | StdDev   | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------ |-----------:|-----------:|---------:|------:|--------:|-----------:|------------:|
| MarkAsProcessedAsync    |   301.6 μs | 1,021.8 μs | 56.01 μs |  1.37 |    0.29 |   33.91 KB |        1.07 |
| GetExpiredMessagesAsync | 4,842.6 μs | 1,011.4 μs | 55.44 μs | 21.94 |    3.04 | 2184.04 KB |       68.92 |
| AddAsync                |   127.6 μs |   175.2 μs |  9.60 μs |  0.58 |    0.09 |   23.42 KB |        0.74 |
| GetMessageAsync         |   224.5 μs |   661.6 μs | 36.26 μs |  1.00 |    0.00 |   31.69 KB |        1.00 |
