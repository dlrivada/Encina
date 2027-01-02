```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 0.80GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.53 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                              | Mean        | Error       | StdDev   | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------------------ |------------:|------------:|---------:|------:|--------:|-----------:|------------:|
| &#39;AddAsync single message&#39;           |    91.46 μs |   195.37 μs | 10.71 μs |  1.00 |    0.00 |    2.77 KB |        1.00 |
| &#39;GetPendingMessagesAsync batch=10&#39;  |   794.68 μs | 1,056.79 μs | 57.93 μs |  8.77 |    1.10 |  141.82 KB |       51.14 |
| &#39;GetPendingMessagesAsync batch=100&#39; | 4,312.50 μs |   787.29 μs | 43.15 μs | 47.62 |    5.18 | 1297.82 KB |      467.95 |
| MarkAsProcessedAsync                |   220.41 μs |   292.05 μs | 16.01 μs |  2.43 |    0.31 |   11.71 KB |        4.22 |
