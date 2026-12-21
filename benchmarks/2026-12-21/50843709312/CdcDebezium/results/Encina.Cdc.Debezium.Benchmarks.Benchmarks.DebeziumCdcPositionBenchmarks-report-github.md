```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.75GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.83 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method         | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------- |----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| CreatePosition |  8.187 ns |  2.711 ns | 0.1486 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes      | 53.871 ns | 11.717 ns | 0.6423 ns |  6.58 |    0.12 | 0.0181 |     304 B |       12.67 |
| ToBytes        | 44.125 ns |  8.883 ns | 0.4869 ns |  5.39 |    0.10 | 0.0091 |     152 B |        6.33 |
