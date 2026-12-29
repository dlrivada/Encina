```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.51GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.42 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method         | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------- |----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| CreatePosition |  4.420 ns | 0.9244 ns | 0.0507 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes      | 27.200 ns | 9.2706 ns | 0.5082 ns |  6.15 |    0.12 | 0.0181 |     304 B |       12.67 |
| ToBytes        | 20.686 ns | 1.3535 ns | 0.0742 ns |  4.68 |    0.05 | 0.0091 |     152 B |        6.33 |
