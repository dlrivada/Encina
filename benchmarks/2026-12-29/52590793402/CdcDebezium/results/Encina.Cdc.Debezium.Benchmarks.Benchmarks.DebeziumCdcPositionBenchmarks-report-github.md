```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.23GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.41 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method         | Mean      | Error      | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------- |----------:|-----------:|----------:|------:|--------:|-------:|----------:|------------:|
| CreatePosition |  7.589 ns |  0.6702 ns | 0.0367 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes      | 49.743 ns | 41.8283 ns | 2.2927 ns |  6.55 |    0.26 | 0.0181 |     304 B |       12.67 |
| ToBytes        | 41.865 ns |  1.8160 ns | 0.0995 ns |  5.52 |    0.03 | 0.0091 |     152 B |        6.33 |
