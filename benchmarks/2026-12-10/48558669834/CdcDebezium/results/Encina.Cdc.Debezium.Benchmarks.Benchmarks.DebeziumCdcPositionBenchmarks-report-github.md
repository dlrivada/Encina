```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.23GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.29 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method         | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------- |----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| CreatePosition |  8.380 ns |  1.737 ns | 0.0952 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes      | 57.233 ns | 23.117 ns | 1.2671 ns |  6.83 |    0.15 | 0.0181 |     304 B |       12.67 |
| ToBytes        | 45.492 ns |  7.016 ns | 0.3846 ns |  5.43 |    0.07 | 0.0091 |     152 B |        6.33 |
