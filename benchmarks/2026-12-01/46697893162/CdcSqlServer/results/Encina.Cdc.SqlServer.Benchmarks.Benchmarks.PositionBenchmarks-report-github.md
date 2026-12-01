```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.43GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.83 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 1.844 ns | 0.6962 ns | 0.0382 ns |  0.55 |    0.02 |      - |         - |        0.00 |
| CreatePosition   | 3.368 ns | 1.6050 ns | 0.0880 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 4.389 ns | 1.8779 ns | 0.1029 ns |  1.30 |    0.04 | 0.0014 |      24 B |        1.00 |
| ToBytes          | 3.479 ns | 0.9397 ns | 0.0515 ns |  1.03 |    0.03 | 0.0019 |      32 B |        1.33 |
