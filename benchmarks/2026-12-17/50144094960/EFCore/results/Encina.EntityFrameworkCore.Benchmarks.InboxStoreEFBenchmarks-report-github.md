```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.24GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.01 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                  | Mean       | Error      | StdDev   | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------ |-----------:|-----------:|---------:|------:|--------:|-----------:|------------:|
| MarkAsProcessedAsync    |   272.7 μs |   432.9 μs | 23.73 μs |  1.18 |    0.10 |   33.91 KB |        1.07 |
| GetExpiredMessagesAsync | 8,721.8 μs | 1,322.3 μs | 72.48 μs | 37.78 |    1.30 | 2184.04 KB |       68.92 |
| AddAsync                |   141.8 μs |   102.1 μs |  5.60 μs |  0.61 |    0.03 |   23.42 KB |        0.74 |
| GetMessageAsync         |   231.1 μs |   159.9 μs |  8.77 μs |  1.00 |    0.00 |   31.69 KB |        1.00 |
