```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.66GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.51 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method               | Mean       | Error      | StdDev    | Ratio  | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------- |-----------:|-----------:|----------:|-------:|--------:|-------:|----------:|------------:|
| CompareFilePositions |   4.172 ns |  0.4435 ns | 0.0243 ns |   0.62 |    0.01 |      - |         - |        0.00 |
| CreateGtidPosition   |   6.722 ns |  1.0751 ns | 0.0589 ns |   1.00 |    0.00 | 0.0024 |      40 B |        1.00 |
| FromBytes            | 561.226 ns | 81.4731 ns | 4.4658 ns |  83.50 |    0.85 | 0.0410 |     688 B |       17.20 |
| ToBytes              | 783.037 ns | 98.2230 ns | 5.3839 ns | 116.50 |    1.12 | 0.0296 |     504 B |       12.60 |
