```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.19GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 9.29 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method               | Mean     | Error    | StdDev  | Ratio | Allocated | Alloc Ratio |
|--------------------- |---------:|---------:|--------:|------:|----------:|------------:|
| OpenAndExecuteScalar | 310.3 μs | 47.84 μs | 2.62 μs |  1.00 |   5.81 KB |        1.00 |
