```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 2.87GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.47 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method         | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------- |----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| CreatePosition |  8.698 ns |  1.190 ns | 0.0652 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes      | 51.252 ns | 26.308 ns | 1.4420 ns |  5.89 |    0.15 | 0.0181 |     304 B |       12.67 |
| ToBytes        | 39.895 ns |  7.167 ns | 0.3928 ns |  4.59 |    0.05 | 0.0091 |     152 B |        6.33 |
