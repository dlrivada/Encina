```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.54GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 8.49 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                           | Mean       | Error    | StdDev   | Ratio | RatioSD | Allocated | Alloc Ratio |
|--------------------------------- |-----------:|---------:|---------:|------:|--------:|----------:|------------:|
| AddAsync_Single                  |   879.0 μs | 346.6 μs | 19.00 μs |  1.00 |    0.00 |  17.56 KB |        1.00 |
| GetPendingMessagesAsync_Batch100 | 1,013.6 μs | 575.4 μs | 31.54 μs |  1.15 |    0.04 | 125.52 KB |        7.15 |
