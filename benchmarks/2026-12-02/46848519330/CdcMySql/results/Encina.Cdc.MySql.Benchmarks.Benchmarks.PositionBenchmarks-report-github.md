```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.76GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.56 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method               | Mean       | Error      | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------- |-----------:|-----------:|----------:|------:|--------:|-------:|----------:|------------:|
| CompareFilePositions |   4.255 ns |  0.1857 ns | 0.0102 ns |  0.63 |    0.00 |      - |         - |        0.00 |
| CreateGtidPosition   |   6.729 ns |  0.3142 ns | 0.0172 ns |  1.00 |    0.00 | 0.0005 |      40 B |        1.00 |
| FromBytes            | 560.668 ns | 15.7093 ns | 0.8611 ns | 83.32 |    0.22 | 0.0076 |     688 B |       17.20 |
| ToBytes              | 666.638 ns | 26.8021 ns | 1.4691 ns | 99.07 |    0.29 | 0.0057 |     504 B |       12.60 |
