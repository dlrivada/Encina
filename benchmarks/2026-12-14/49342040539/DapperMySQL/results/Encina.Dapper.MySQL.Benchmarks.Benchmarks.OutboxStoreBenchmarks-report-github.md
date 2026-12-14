```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.67GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 9.97 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                           | Mean       | Error        | StdDev      | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------------------- |-----------:|-------------:|------------:|------:|--------:|-------:|----------:|------------:|
| AddAsync_Single                  | 3,054.6 μs | 18,319.73 μs | 1,004.17 μs |  1.00 |    0.00 |      - |   6.61 KB |        1.00 |
| GetPendingMessagesAsync_Batch100 |   456.6 μs |     38.47 μs |     2.11 μs |  0.16 |    0.05 | 2.9297 |   51.1 KB |        7.73 |
