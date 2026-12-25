```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.47GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 8.34 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method               | Mean     | Error   | StdDev   | Ratio | Gen0   | Allocated | Alloc Ratio |
|--------------------- |---------:|--------:|---------:|------:|-------:|----------:|------------:|
| OpenAndExecuteScalar | 210.5 μs | 6.96 μs | 10.21 μs |  1.00 | 0.2441 |   5.86 KB |        1.00 |
