```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.27GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.85 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 1.918 ns | 0.3087 ns | 0.0169 ns |  0.53 |    0.01 |      - |         - |        0.00 |
| CreatePosition   | 3.637 ns | 1.8267 ns | 0.1001 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 4.753 ns | 0.2924 ns | 0.0160 ns |  1.31 |    0.03 | 0.0014 |      24 B |        1.00 |
| ToBytes          | 4.002 ns | 0.5256 ns | 0.0288 ns |  1.10 |    0.03 | 0.0019 |      32 B |        1.33 |
